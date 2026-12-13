//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using System;

namespace GameMain
{
    /// <summary>
    /// 流程元数据：由 Tools/ProcedureScaffolder 扫描，用于自动生成 ProcedureEnum、
    /// 跳转 switch，并把流程类型同步到入口场景的可用流程列表。
    /// 只需标记作为「流程跳转目标」的业务流程（启动链流程不需要标记）。
    /// </summary>
    [AttributeUsage(AttributeTargets.Class, Inherited = false)]
    public sealed class ProcedureMetaAttribute : Attribute
    {
        /// <summary>流程编号（ProcedureEnum 的枚举值）。</summary>
        public int Id { get; }

        /// <summary>流程名称（ProcedureEnum 的枚举成员名，支持中文）。</summary>
        public string Name { get; }

        public ProcedureMetaAttribute(int id, string name)
        {
            Id = id;
            Name = name;
        }
    }
}
