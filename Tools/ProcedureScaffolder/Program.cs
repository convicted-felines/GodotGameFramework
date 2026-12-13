using System.Text;
using System.Text.RegularExpressions;

namespace ProcedureScaffolder
{
    /// <summary>
    /// 流程脚手架（对应 Unity 侧的 ProcedureScaffolder 编辑器工具）。
    /// 扫描流程目录下的 [ProcedureMeta(id, "名称")]，反向生成：
    ///   1. ProcedureBase.cs 中的 ProcedureEnum 与 ChangeToTargetProcedure 的 switch（标记区域内）；
    ///   2. 入口场景 GameEntry.tscn 中 ProcedureComponent 的 m_AvailableProcedureTypeNames 列表（只增不减）。
    ///
    /// 用法:
    ///   ProcedureScaffolder regenerate [--root &lt;dir&gt;] [--namespace &lt;ns&gt;]
    ///                                  [--procedure-dir &lt;dir&gt;] [--base-file &lt;file&gt;] [--scene-file &lt;file&gt;]
    ///
    /// 选项（路径均可相对 --root）:
    ///   --root          项目根目录        (默认: 当前目录)
    ///   --namespace     流程类命名空间     (默认: GameMain)
    ///   --procedure-dir 流程代码目录      (默认: MainGame/Scripts/Procedure)
    ///   --base-file     流程基类文件      (默认: &lt;procedure-dir&gt;/ProcedureBase.cs)
    ///   --scene-file    入口场景文件      (默认: MainGame/Scene/GameEntry.tscn)
    /// </summary>
    internal static class Program
    {
        private const string EnumBegin = "// <procedure-enum>";
        private const string EnumEnd = "// </procedure-enum>";
        private const string SwitchBegin = "// <procedure-switch>";
        private const string SwitchEnd = "// </procedure-switch>";

        private static readonly Regex s_MetaRegex = new(
            @"\[ProcedureMeta\(\s*(\d+)\s*,\s*""([^""]+)""\s*\)\]\s*public\s+class\s+([\p{L}_][\p{L}\p{N}_]*)",
            RegexOptions.Compiled);

        private static readonly Regex s_SceneListRegex = new(
            @"m_AvailableProcedureTypeNames\s*=\s*PackedStringArray\((?<list>[^)]*)\)",
            RegexOptions.Compiled);

        private sealed class ProcedureInfo
        {
            public int Id;
            public string Name = string.Empty;
            public string ClassName = string.Empty;
        }

        private static int Main(string[] args)
        {
            string root = Directory.GetCurrentDirectory();
            string ns = "GameMain";
            string procedureDir = Path.Combine("MainGame", "Scripts", "Procedure");
            string? baseFile = null;
            string? sceneFile = null;

            for (int i = 0; i < args.Length; i++)
            {
                switch (args[i])
                {
                    case "--root" when i + 1 < args.Length: root = Path.GetFullPath(args[++i]); break;
                    case "--namespace" when i + 1 < args.Length: ns = args[++i]; break;
                    case "--procedure-dir" when i + 1 < args.Length: procedureDir = args[++i]; break;
                    case "--base-file" when i + 1 < args.Length: baseFile = args[++i]; break;
                    case "--scene-file" when i + 1 < args.Length: sceneFile = args[++i]; break;
                }
            }

            string command = args.Length > 0 && !args[0].StartsWith("--") ? args[0].ToLowerInvariant() : "regenerate";
            if (command != "regenerate")
            {
                Console.Error.WriteLine($"Unknown command: {command}");
                return 1;
            }

            baseFile ??= Path.Combine(procedureDir, "ProcedureBase.cs");
            sceneFile ??= Path.Combine("MainGame", "Scene", "GameEntry.tscn");

            try
            {
                List<ProcedureInfo> infos = ScanProcedures(Path.Combine(root, procedureDir));
                if (infos.Count == 0)
                {
                    Console.Error.WriteLine("[SCAFFOLD] ERROR no [ProcedureMeta] found, nothing changed.");
                    return 1;
                }

                if (!Validate(infos))
                {
                    return 1;
                }

                RewriteBaseFile(Path.Combine(root, baseFile), infos);
                int added = SyncScene(Path.Combine(root, sceneFile), ns, infos);

                Console.WriteLine($"[SCAFFOLD] DONE procedures={infos.Count} sceneAdded={added}");
                return 0;
            }
            catch (Exception ex)
            {
                Console.Error.WriteLine("[SCAFFOLD] ERROR " + ex.Message);
                return 1;
            }
        }

        private static List<ProcedureInfo> ScanProcedures(string procedureRoot)
        {
            var result = new List<ProcedureInfo>();
            if (!Directory.Exists(procedureRoot))
            {
                return result;
            }

            foreach (string file in Directory.GetFiles(procedureRoot, "*.cs", SearchOption.AllDirectories))
            {
                string source = File.ReadAllText(file);
                foreach (Match match in s_MetaRegex.Matches(source))
                {
                    result.Add(new ProcedureInfo
                    {
                        Id = int.Parse(match.Groups[1].Value),
                        Name = match.Groups[2].Value,
                        ClassName = match.Groups[3].Value
                    });
                }
            }

            return result.OrderBy(info => info.Id).ToList();
        }

        private static bool Validate(List<ProcedureInfo> infos)
        {
            bool valid = true;
            foreach (var group in infos.GroupBy(info => info.Id))
            {
                if (group.Count() > 1)
                {
                    Console.Error.WriteLine($"[SCAFFOLD] ERROR duplicate id {group.Key}: {string.Join(", ", group.Select(info => info.ClassName))}");
                    valid = false;
                }
            }

            foreach (var group in infos.GroupBy(info => info.Name))
            {
                if (group.Count() > 1)
                {
                    Console.Error.WriteLine($"[SCAFFOLD] ERROR duplicate name {group.Key}: {string.Join(", ", group.Select(info => info.ClassName))}");
                    valid = false;
                }
            }

            return valid;
        }

        private static void RewriteBaseFile(string baseFilePath, List<ProcedureInfo> infos)
        {
            if (!File.Exists(baseFilePath))
            {
                throw new FileNotFoundException($"Procedure base file not found: {baseFilePath}");
            }

            string source = File.ReadAllText(baseFilePath);
            // 跟随源文件的换行风格，避免产生全文件换行符噪音
            string newline = source.Contains("\r\n") ? "\r\n" : "\n";

            var enumBody = new StringBuilder();
            enumBody.AppendLine(EnumBegin);
            enumBody.AppendLine("    public enum ProcedureEnum : int");
            enumBody.AppendLine("    {");
            enumBody.AppendLine("        Unknown = 0,");
            foreach (ProcedureInfo info in infos)
            {
                enumBody.AppendLine($"        {info.Name} = {info.Id},");
            }

            enumBody.AppendLine("    }");

            var switchBody = new StringBuilder();
            switchBody.AppendLine(SwitchBegin);
            switchBody.AppendLine("            switch (procedureId)");
            switchBody.AppendLine("            {");
            foreach (ProcedureInfo info in infos)
            {
                switchBody.AppendLine($"                case ProcedureEnum.{info.Name}:");
                switchBody.AppendLine($"                    ChangeState<{info.ClassName}>(procedureOwner);");
                switchBody.AppendLine("                    break;");
                switchBody.AppendLine();
            }

            switchBody.AppendLine("                default:");
            switchBody.AppendLine("                    Log.Warning(\"procedure not exist '{0}'.\", procedureId);");
            switchBody.AppendLine("                    break;");
            switchBody.AppendLine("            }");

            string enumContent = enumBody.ToString().Replace(Environment.NewLine, newline);
            string switchContent = switchBody.ToString().Replace(Environment.NewLine, newline);
            source = ReplaceRegion(source, EnumBegin, EnumEnd, enumContent);
            source = ReplaceRegion(source, SwitchBegin, SwitchEnd, switchContent);
            File.WriteAllText(baseFilePath, source, new UTF8Encoding(false));
        }

        /// <summary>
        /// 替换标记区域内容，保留结束标记的原有缩进。
        /// content 以开始标记开头、不含结束标记。
        /// </summary>
        private static string ReplaceRegion(string source, string begin, string end, string content)
        {
            string pattern = Regex.Escape(begin) + @"[\s\S]*?(?<indent>[ \t]*)" + Regex.Escape(end);
            if (!Regex.IsMatch(source, pattern))
            {
                throw new InvalidOperationException("Missing generated region: " + begin);
            }

            return Regex.Replace(source, pattern, match => content + match.Groups["indent"].Value + end);
        }

        /// <summary>
        /// 把扫描到的流程类型同步到入口场景的 m_AvailableProcedureTypeNames（只增不减）。
        /// 返回新添加的条目数。
        /// </summary>
        private static int SyncScene(string scenePath, string ns, List<ProcedureInfo> infos)
        {
            if (!File.Exists(scenePath))
            {
                Console.WriteLine($"[SCAFFOLD] WARN scene file not found: {scenePath}, skip scene sync.");
                return 0;
            }

            string source = File.ReadAllText(scenePath);
            Match match = s_SceneListRegex.Match(source);
            if (!match.Success)
            {
                Console.WriteLine("[SCAFFOLD] WARN m_AvailableProcedureTypeNames not found in scene, skip scene sync.");
                return 0;
            }

            var existing = new List<string>();
            foreach (Match entry in Regex.Matches(match.Groups["list"].Value, "\"([^\"]*)\""))
            {
                existing.Add(entry.Groups[1].Value);
            }

            int added = 0;
            foreach (ProcedureInfo info in infos)
            {
                string typeName = ns + "." + info.ClassName;
                if (!existing.Contains(typeName))
                {
                    existing.Add(typeName);
                    added++;
                }
            }

            if (added == 0)
            {
                return 0;
            }

            string newList = string.Join(", ", existing.Select(t => $"\"{t}\""));
            string newSource = string.Concat(
                source.AsSpan(0, match.Index),
                $"m_AvailableProcedureTypeNames = PackedStringArray({newList})",
                source.AsSpan(match.Index + match.Length));
            File.WriteAllText(scenePath, newSource, new UTF8Encoding(false));
            return added;
        }
    }
}
