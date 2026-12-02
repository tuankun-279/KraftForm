using NUnit.Framework;
using StudioTemplate.EditorTools;

namespace StudioTemplate.Tests
{
    public class ProjectSettingsTests
    {
        /// <summary>Fails until Tools/StudioTemplate/Project/Apply Mobile Settings has been run and a URP asset exists.</summary>
        [Test]
        public void ProjectUsesTheStudioMobileSettings()
        {
            var problems = ProjectSetup.Problems();
            Assert.IsEmpty(problems, "Run Tools/StudioTemplate/Project/Apply Mobile Settings:\n- " + string.Join("\n- ", problems));
        }
    }
}
