# Skill riêng của dự án SON

Mỗi skill là một thư mục con có file `SKILL.md`:

```
.claude/skills/
└── ten-skill/
    ├── SKILL.md        # bắt buộc: frontmatter name + description, rồi nội dung hướng dẫn
    └── ...             # tùy chọn: scripts/, references/, mẫu...
```

Ví dụ `SKILL.md`:

```markdown
---
name: ten-skill
description: Một câu nói khi nào Claude nên dùng skill này.
---

# Hướng dẫn
...
```

Claude Code tự nạp các skill ở đây khi mở repo. Skill cá nhân (dùng cho mọi dự án) đặt ở `%USERPROFILE%\.claude\skills\`.
