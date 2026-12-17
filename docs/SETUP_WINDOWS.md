# Cài đặt môi trường phát triển SON trên Windows

Làm theo thứ tự. Các lệnh chạy trong **PowerShell** (không cần quyền admin, trừ khi winget hỏi).

## 1. Git + Git LFS

```powershell
winget install --id Git.Git -e
winget install --id GitHub.GitLFS -e
git lfs install            # chạy 1 lần cho tài khoản Windows
```

## 2. Lấy mã nguồn

```powershell
cd E:\Code
git clone https://github.com/Phi-Sin/SON_Game.git
cd SON_Game
git lfs pull
```

> Thư mục `E:\Code\SON` (spec, ảnh tham chiếu, âm thanh) giữ nguyên làm kho tư liệu.
> Tài sản nào dùng trong game thì copy vào `Assets/_Project/...` của repo này để LFS quản lý.

## 3. Unity Hub + Unity 6 LTS

```powershell
winget install --id Unity.UnityHub -e
```

Dự án dùng **Unity 6.7 LTS (`6000.7.1f1`)**. Cách nhanh nhất là cài bằng Unity CLI (mục 5) rồi chạy
`unity install 6000.7.1f1 -m windows-il2cpp documentation` (Hub 4 tự thấy bản vừa cài; trình cài sẽ hỏi quyền admin).
Hoặc trong Unity Hub → **Installs → Install Editor** → chọn bản **Unity 6 có nhãn LTS mới nhất**, kèm module:
*Windows Build Support (IL2CPP)*, *Microsoft Visual Studio Community* (hoặc dùng Rider/VS Code), *Documentation*.

> Project đã có sẵn trong repo (GĐ0 xong). Máy mới chỉ cần clone, `git lfs pull`, rồi Hub → **Projects → Add → Add project from disk** chọn `E:\Code\SON_Game`
> (hoặc `unity projects add E:\Code\SON_Game`). Lần mở đầu tiên Unity sẽ hỏi chấp nhận *Software Terms*. Đoạn dưới chỉ để tham khảo cách project được tạo.

Tạo project: **Projects → New project → Universal 3D (URP)**, *Location* = `E:\Code`, *Project name* = `SON_Game`
(tức là tạo ngay trong thư mục repo đã clone; Unity sẽ thêm `Assets/`, `Packages/`, `ProjectSettings/` bên cạnh `docs/`).
Nếu Hub báo thư mục không trống: tạo project ở thư mục tạm rồi copy 3 thư mục `Assets`, `Packages`, `ProjectSettings` vào repo.

Sau khi mở project: **Edit → Project Settings → Editor**
- *Version Control Mode* = **Visible Meta Files**
- *Asset Serialization Mode* = **Force Text**

## 4. Smart Merge cho scene/prefab (1 lần)

Thay `<VERSION>` bằng phiên bản Unity đã cài (xem trong Unity Hub):

```powershell
git config merge.unityyamlmerge.name "Unity SmartMerge"
git config merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/<VERSION>/Editor/Data/Tools/UnityYAMLMerge.exe' merge -p %O %B %A %A"
git config merge.unityyamlmerge.recursive binary
```

## 5. Unity CLI (cho Claude Code điều khiển Editor)

```powershell
irm https://unity.com/install.ps1 | iex
# mở PowerShell mới
unity --version
unity pipeline install --project-path E:\Code\SON_Game   # cài com.unity.pipeline vào project
unity status --until-ready --project-path E:\Code\SON_Game
```

## 6. Claude Code + plugin / skill

Cài Claude Code (nếu chưa có): xem https://docs.claude.com/en/docs/claude-code/setup

Mở Claude Code trong `E:\Code\SON_Game`. File `.claude/settings.json` trong repo đã khai báo sẵn các marketplace,
Claude Code sẽ hỏi bạn có tin cậy và cài không. Hoặc cài tay:

```text
/plugin marketplace add Unity-Technologies/unity-agent-plugin
/plugin install unity@unity-agent-plugin
/plugin install superpowers@claude-plugins-official
```

| Plugin / công cụ | Mã nguồn | Dùng để làm gì |
| :--- | :--- | :--- |
| **unity** (Unity chính thức) | [Unity-Technologies/unity-agent-plugin](https://github.com/Unity-Technologies/unity-agent-plugin) — Unity Companion License | 35 skill Unity: tạo project, package, URP post-processing, 2D pixel perfect, sprite atlas, UI Toolkit, audio, localization, Unity CLI/Pipeline |
| **superpowers** | [obra/superpowers](https://github.com/obra/superpowers) — MIT | Quy trình: brainstorm → viết plan → TDD → debug có hệ thống → review |
| **MCP for Unity** (tùy chọn) | [CoplayDev/unity-mcp](https://github.com/CoplayDev/unity-mcp) — MIT | Cầu MCP để AI tạo GameObject, sửa scene, chạy test trong Editor. Dùng khi không dùng Unity CLI, hoặc với Claude Desktop |

### MCP for Unity (tùy chọn, mã nguồn mở)

```powershell
powershell -ExecutionPolicy ByPass -c "irm https://astral.sh/uv/install.ps1 | iex"   # uv + Python 3.10+
```

Trong Unity: **Window → Package Manager → + → Add package from git URL**:
`https://github.com/CoplayDev/unity-mcp.git?path=/MCPForUnity#main`
rồi **Window → MCP for Unity → Configure All Detected Clients** (tự ghi cấu hình cho Claude Code).

Skill `unity-mcp-orchestrator` (đã có trong tài khoản Claude của bạn) hướng dẫn Claude dùng các tool này.

> Khuyến nghị: dùng **Unity CLI + Pipeline** làm đường chính (skill Unity chính thức khuyên vậy khi có shell),
> MCP for Unity làm phương án dự phòng. Không cần bật cả hai cùng lúc.

## 7. Công cụ đồ họa / âm thanh (khuyến nghị)

- **Aseprite** (sprite, đọc trực tiếp bằng package 2D Aseprite Importer) — hoặc LibreSprite (miễn phí, mã nguồn mở)
- **Blender** (khối địa hình 3D bậc thang, UV 16 texel/unit) — `winget install BlenderFoundation.Blender`
- **Audacity** (cắt/chuẩn hóa SFX) — `winget install Audacity.Audacity`

## Kiểm tra cuối

- `git lfs ls-files` liệt kê được file ảnh sau commit đầu tiên có ảnh
- Unity mở project không lỗi console
- Trong Claude Code: hỏi "dùng skill using-unity kiểm tra project" → Claude chạy được `unity status`
