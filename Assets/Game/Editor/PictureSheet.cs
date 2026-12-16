using System.IO;
using System.Text;
using KraftForm.Core;
using UnityEditor;
using UnityEngine;

namespace KraftForm.EditorTools
{
    /// <summary>Writes a page with many generated pictures, so the owner can skim what the generator makes.</summary>
    public static class PictureSheet
    {
        const int Count = 60;
        /// <summary>In the order of the palette in <see cref="PictureMasks"/>.</summary>
        static readonly string[] Hex = { "#d9503f", "#3f7cac", "#e9a92c", "#4f9d69", "#8e6bbf", "#e57f35", "#2f9c9c", "#cf6690" };
        /// <summary>Laid over the part's colour so neighbouring pieces can be told apart.</summary>
        static readonly string[] Tint = { "#ffffff00", "#ffffff40", "#3b2a1a26", "#ffffff73", "#3b2a1a45", "#ffffff20" };

        [MenuItem("Tools/KraftForm/Build/Picture Contact Sheet")]
        public static void Write()
        {
            var sb = new StringBuilder("<!DOCTYPE html><html lang=\"en\"><head><meta charset=\"utf-8\"><meta name=\"viewport\" content=\"width=device-width,initial-scale=1\"><title>KraftForm generated pictures</title><style>body{margin:0;padding:16px;background:#eadcc4;color:#2e2318;font:15px/1.4 system-ui,sans-serif}h1{font-size:22px;margin:0 0 12px}main{display:grid;grid-template-columns:repeat(auto-fill,minmax(150px,1fr));gap:12px}figure{margin:0;background:#f6efe2;padding:10px}svg{width:100%;display:block}figcaption{margin-top:6px}</style></head><body><h1>KraftForm generated pictures</h1><main>");
            for (int n = 1; n <= Count; n++) Add(sb, PictureGenerator.Build(n));
            sb.Append("</main></body></html>");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "../Logs/picture-sheet.html"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString());
            Debug.Log("Picture contact sheet: " + path);
        }

        static void Add(StringBuilder sb, PicturePuzzle p)
        {
            int pieces = 0;
            sb.Append("<figure><svg viewBox=\"0 0 ").Append(p.Cols * 10).Append(' ').Append(p.Rows * 10).Append("\" role=\"img\" aria-label=\"Picture ").Append(p.Number).Append("\">");
            for (int i = 0; i < p.Parts.Length; i++)
            {
                sb.Append("<g>");
                for (int j = 0; j < p.Parts[i].Pieces.Length; j++)
                {
                    var pc = p.Parts[i].Pieces[j];
                    pieces++;
                    var d = new StringBuilder();
                    for (int k = 0; k < pc.Count; k++) d.Append(Cell((pc.SolC + pc.Xs[k]) * 10, (pc.SolR + pc.Ys[k]) * 10, pc.Masks[k]));
                    sb.Append("<path d=\"").Append(d).Append("\" fill=\"").Append(Hex[p.PartColours[i]]).Append("\"/><path d=\"").Append(d).Append("\" fill=\"").Append(Tint[j % Tint.Length]).Append("\"/>");
                }
                sb.Append("</g>");
            }
            foreach (int k in p.EyeCells)
                sb.Append("<circle cx=\"").Append(k % p.Cols * 10 + 5).Append("\" cy=\"").Append(k / p.Cols * 10 + 5).Append("\" r=\"2.4\" fill=\"#2e2318\"/>");
            sb.Append("</svg><figcaption>").Append(p.Number).Append(": ").Append(p.Parts.Length).Append(p.Parts.Length == 1 ? " part, " : " parts, ").Append(pieces).Append(" pieces</figcaption></figure>");
        }

        static string Cell(int x, int y, int mask)
        {
            string a = x + " " + y, b = (x + 10) + " " + y, c = (x + 10) + " " + (y + 10), d = x + " " + (y + 10);
            switch (mask)
            {
                case CellMask.TopLeft: return "M" + a + "L" + b + "L" + d + "Z";
                case CellMask.TopRight: return "M" + a + "L" + b + "L" + c + "Z";
                case CellMask.BottomLeft: return "M" + a + "L" + c + "L" + d + "Z";
                case CellMask.BottomRight: return "M" + b + "L" + c + "L" + d + "Z";
                default: return "M" + a + "L" + b + "L" + c + "L" + d + "Z";
            }
        }
    }
}
