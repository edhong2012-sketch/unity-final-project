using System.IO;
using LowSignal.Core;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace LowSignal.Editor
{
    // Writes Resources/Credits.txt from docs/ASSET-LOG.md (T28). Builds run this first.
    public static class CreditsBuilder
    {
        const string OutputPath = "Assets/_Project/Resources/Credits.txt";

        [MenuItem("Tools/Build/Update Credits")]
        public static void Build()
        {
            string log = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "docs", "ASSET-LOG.md"));
            var text = new StringBuilder();
            text.AppendLine(GameInfo.Title);
            text.AppendLine();
            text.AppendLine("Design, direction and playtesting   Edwin");
            text.AppendLine("Tutor   Julian (Coding Minds)");
            text.AppendLine("Code, placeholder art and sound   AI coding agents (Claude Code, Codex)");
            text.AppendLine("Engine   Unity 6, Universal Render Pipeline");
            text.AppendLine();
            text.AppendLine("Third-party assets");
            foreach (var row in File.ReadAllLines(log).Where(line => line.StartsWith("| `")))
            {
                var cells = row.Split('|').Select(cell => cell.Trim()).ToArray();
                // | Path | What | Source | Author | Licence | Credit required? | Added |
                if (cells.Length < 7) continue;
                text.AppendLine($"{cells[2]}  /  {cells[4]}  /  {cells[5]}");
            }
            File.WriteAllText(OutputPath, text.ToString());
            AssetDatabase.ImportAsset(OutputPath);
            Debug.Log("Credits written from ASSET-LOG.md.");
        }
    }
}
