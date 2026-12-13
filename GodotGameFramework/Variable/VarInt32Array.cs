//------------------------------------------------------------
// GodotGameFramework
//------------------------------------------------------------

using GameFramework;

namespace GodotGameFramework
{
    /// <summary>
    /// int[] 类型的变量包装（对应 Unity 版本的 VarInt32Array）。
    /// 常用于流程间传递界面编号数组等数据。
    /// </summary>
    public sealed class VarInt32Array : Variable<int[]>
    {
        public VarInt32Array() { }

        public static implicit operator VarInt32Array(int[] value)
        {
            VarInt32Array varValue = ReferencePool.Acquire<VarInt32Array>();
            varValue.Value = value;
            return varValue;
        }

        public static implicit operator int[](VarInt32Array value)
        {
            return value?.Value;
        }
    }
}
