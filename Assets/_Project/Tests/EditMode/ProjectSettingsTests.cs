using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace SON.Tests
{
    /// <summary>Khóa các thiết lập nền móng của GĐ0 (P0-06) để không bị đổi nhầm.</summary>
    public class ProjectSettingsTests
    {
        [Test]
        public void FixedTimestep_Is60Hz()
        {
            Assert.That(Time.fixedDeltaTime, Is.EqualTo(1f / 60f).Within(1e-5f));
        }

        [Test]
        public void AssetSerialization_IsForceText()
        {
            Assert.That(EditorSettings.serializationMode, Is.EqualTo(SerializationMode.ForceText));
        }

        [Test]
        public void VersionControl_UsesVisibleMetaFiles()
        {
            Assert.That(VersionControlSettings.mode, Is.EqualTo("Visible Meta Files"));
        }
    }
}
