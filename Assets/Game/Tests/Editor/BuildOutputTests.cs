using KraftForm.EditorTools;
using NUnit.Framework;

namespace KraftForm.Tests
{
    /// <summary>The suggested build file name and the -outputPath argument (owner 2026-12-10).</summary>
    public class BuildOutputTests
    {
        [Test]
        public void SuggestedName_HasProductVersionAndCode()
        {
            Assert.AreEqual("KraftForm-0.2.0-vc2.aab", BuildOutput.SuggestedName("KraftForm", "0.2.0", 2, "aab"));
            Assert.AreEqual("KraftForm-0.2.0-vc2-dev.apk", BuildOutput.SuggestedName("KraftForm", "0.2.0", 2, ".apk", "dev"));
        }

        [Test]
        public void SuggestedName_HasNoSpacesOrBadCharacters()
        {
            Assert.AreEqual("Kraft_Form_Puzzle-1.0-vc10.aab", BuildOutput.SuggestedName("Kraft Form:Puzzle".Replace(':', '_'), "1.0", 10, "aab"));
            StringAssert.DoesNotContain(" ", BuildOutput.SuggestedName("My Game", "1.0 beta", 1, "aab"));
        }

        [Test]
        public void OutputArg_IsRead_CaseInsensitive()
        {
            var args = new[] { "Unity.exe", "-batchmode", "-OUTPUTPATH", "D:/Builds/x.aab", "-quit" };
            Assert.AreEqual("D:/Builds/x.aab", BuildOutput.Arg(args, BuildOutput.OutputArg));
        }

        [Test]
        public void OutputArg_MissingOrWithoutValue_IsNull()
        {
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe", "-batchmode" }, BuildOutput.OutputArg));
            Assert.IsNull(BuildOutput.Arg(new[] { "Unity.exe", "-outputPath" }, BuildOutput.OutputArg));
        }
    }
}
