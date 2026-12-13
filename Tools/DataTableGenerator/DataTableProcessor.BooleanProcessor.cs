using System.IO;

namespace DataTableGenerator
{
    public sealed partial class DataTableProcessor
    {
        private sealed class BooleanProcessor : GenericDataProcessor<bool>
        {
            public override bool IsSystem => true;
            public override string LanguageKeyword => "bool";

            public override string[] GetTypeStrings() => new[] { "bool", "boolean", "system.boolean" };

            public override bool Parse(string value)
            {
                // 兼容 0/1/true/false（不区分大小写），空值视为 false
                if (string.IsNullOrWhiteSpace(value))
                    return false;

                return value.Trim().ToLowerInvariant() switch
                {
                    "1" or "true" or "yes" => true,
                    "0" or "false" or "no" => false,
                    _ => bool.Parse(value),
                };
            }

            public override void WriteToStream(DataTableProcessor dataTableProcessor, BinaryWriter binaryWriter, string value)
            {
                binaryWriter.Write(Parse(value));
            }
        }
    }
}
