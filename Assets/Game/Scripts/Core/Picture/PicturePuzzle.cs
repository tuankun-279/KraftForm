namespace KraftForm.Core
{
    /// <summary>One whole picture: coloured parts that are filled one after another until the picture is complete.</summary>
    public sealed class PicturePuzzle
    {
        /// <summary>1-based picture number, shown to the player.</summary>
        public int Number { get; internal set; }
        /// <summary>The <see cref="PictureGenerator.Version"/> that made it. Saves keep both, so a picture never changes under a save.</summary>
        public int GeneratorVersion { get; internal set; }
        /// <summary>Index in <see cref="PictureMasks.All"/>, or -1 for a random shape.</summary>
        public int MaskIndex { get; internal set; } = -1;
        public int Rows { get; internal set; }
        public int Cols { get; internal set; }
        /// <summary>The parts in play order. Each is an outline in the whole picture's frame and has exactly one solution.</summary>
        public PictureLevel[] Parts { get; internal set; }
        /// <summary>Per part, an index in the view's palette of <see cref="PictureMasks.Colours"/> colours. Touching parts differ.</summary>
        public int[] PartColours { get; internal set; }
        /// <summary>Cells (row * <see cref="Cols"/> + column) that get an eye once the picture is done; often none.</summary>
        public int[] EyeCells { get; internal set; }
        /// <summary>The generator gave up and returned the built-in picture. Tests keep this from happening.</summary>
        public bool IsFallback { get; internal set; }
    }
}
