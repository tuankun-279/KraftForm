using NUnit.Framework;
using KraftForm.EditorTools;

namespace KraftForm.Tests
{
    public class ProjectSettingsTests
    {
        /// <summary>Fails until Tools/KraftForm/Project/Apply Mobile Settings has been run and a URP asset exists.</summary>
        [Test]
        public void ProjectUsesTheStudioMobileSettings()
        {
            var problems = ProjectSetup.Problems();
            Assert.IsEmpty(problems, "Run Tools/KraftForm/Project/Apply Mobile Settings:\n- " + string.Join("\n- ", problems));
        }
    }
}
