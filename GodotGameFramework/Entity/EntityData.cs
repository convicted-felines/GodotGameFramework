//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;
using Godot;

namespace GodotGameFramework
{
    /// <summary>
    /// 实体数据基类（对应 Unity 版本的 EntityData）。
    /// 配合引用池使用：创建后作为 userData 传给 EntityComponent.ShowEntity，
    /// 实体隐藏时由 EntityLogic.ReleaseData 自动回收。
    /// </summary>
    public abstract class EntityData : IReference
    {
        public EntityData(int entityId, int typeId)
        {
            Id = entityId;
            TypeId = typeId;
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;
        }

        /// <summary>实体编号。</summary>
        public int Id { get; private set; }

        /// <summary>实体类型编号。</summary>
        public int TypeId { get; private set; }

        /// <summary>实体位置（世界坐标）。</summary>
        public Vector3 Position { get; set; }

        /// <summary>实体旋转。</summary>
        public Quaternion Rotation { get; set; }

        public virtual void Clear()
        {
            Id = 0;
            TypeId = 0;
            Position = Vector3.Zero;
            Rotation = Quaternion.Identity;
        }
    }
}
