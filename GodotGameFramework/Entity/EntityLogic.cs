//------------------------------------------------------------
// GodotGameFramework
// Based on UnityGameFramework by Jiang Yin
//------------------------------------------------------------

using GameFramework;
using GameFramework.Entity;
using Godot;
using System;

namespace GodotGameFramework
{
    /// <summary>
    /// 实体逻辑基类。
    /// 用户自己的实体脚本继承此类，挂载在 PackedScene 的根节点上。
    /// 此类只包含生命周期回调，不持有任何 Godot 可见节点引用，
    /// 从而实现"预制体（场景）与逻辑分离"的目标。
    /// </summary>
    public abstract partial class EntityLogic : Node, IEntity
    {
        private int m_Id;
        private string m_EntityAssetName;
        private IEntityGroup m_EntityGroup;
        private bool m_Available;
        private bool m_Visible;
        private Node m_EntityNode;
        private EntityData m_EntityData;
        private int m_DelayGeneration;

        // ── IEntity ──────────────────────────────────────────────────────────

        public int Id => m_Id;

        public string EntityAssetName => m_EntityAssetName;

        /// <summary>实体句柄，即 Node 自身。</summary>
        public object Handle => this;

        public IEntityGroup EntityGroup => m_EntityGroup;

        public bool Available => m_Available;

        public bool Visible
        {
            get => m_Visible;
            set
            {
                m_Visible = value;
                // 同步 Godot 可见性到实体实例根节点（PackedScene 实例化根，由 EntityHelper 注入）。
                // 注意：本类继承自 Node，实体根节点的托管类型未必是 Node3D/CanvasItem
                // （脚本基类为 Node 时可直接挂在可视节点上），需按原生类型判断。
                SetNodeVisible(m_EntityNode ?? this, value);
            }
        }

        /// <summary>
        /// 设置实体实例根节点（由 EntityHelper.CreateEntity 在实例化后调用）。
        /// </summary>
        internal void SetEntityNode(Node entityNode)
        {
            m_EntityNode = entityNode;
        }

        private static void SetNodeVisible(Node target, bool visible)
        {
            switch (target)
            {
                case Node3D node3D:
                    node3D.Visible = visible;
                    break;
                case CanvasItem canvasItem:
                    canvasItem.Visible = visible;
                    break;
                default:
                    // 脚本基类为 Node 但直接挂在可视节点上：托管类型不含 Node3D/CanvasItem，
                    // 通过原生类名判断后设置原生 visible 属性。
                    if (target.IsClass("Node3D") || target.IsClass("CanvasItem"))
                        target.Set("visible", visible);
                    break;
            }
        }

        // ── IEntity 生命周期（由 EntityManager 调用，不要手动调用）────────────

        void IEntity.OnInit(int entityId, string entityAssetName, IEntityGroup entityGroup, bool isNewInstance, object userData)
        {
            m_Id = entityId;
            m_EntityAssetName = entityAssetName;
            m_EntityGroup = entityGroup;
            m_Available = false;
            m_Visible = false;
            OnInit(isNewInstance, userData);
        }

        void IEntity.OnShow(object userData)
        {
            m_Available = true;
            m_EntityData = userData as EntityData;
            Visible = true;
            OnShow(userData);
        }

        void IEntity.OnHide(bool isShutdown, object userData)
        {
            Visible = false;
            m_Available = false;
            // 取消所有未触发的延迟操作（语义对应 Unity 的 StopAllCoroutines）
            m_DelayGeneration++;
            OnHide(isShutdown, userData);
            ReleaseData();
        }

        void IEntity.OnRecycle()
        {
            m_Id = 0;
            OnRecycle();
        }

        void IEntity.OnUpdate(float elapseSeconds, float realElapseSeconds)
        {
            OnUpdate(elapseSeconds, realElapseSeconds);
        }

        void IEntity.OnAttached(IEntity childEntity, object userData)
        {
            OnAttached(childEntity as EntityLogic, userData);
        }

        void IEntity.OnDetached(IEntity childEntity, object userData)
        {
            OnDetached(childEntity as EntityLogic, userData);
        }

        void IEntity.OnAttachTo(IEntity parentEntity, object userData)
        {
            OnAttachTo(parentEntity as EntityLogic, userData);
        }

        void IEntity.OnDetachFrom(IEntity parentEntity, object userData)
        {
            OnDetachFrom(parentEntity as EntityLogic, userData);
        }

        // ── 实体数据与延迟操作 ─────────────────────────────────────────────

        /// <summary>实体数据（OnShow 时由 userData 传入，OnHide 时自动回收到引用池）。</summary>
        public EntityData EntityData => m_EntityData;

        /// <summary>实体类型编号（无实体数据时为 0）。</summary>
        public int TypeId => m_EntityData == null ? 0 : m_EntityData.TypeId;

        /// <summary>
        /// 延迟隐藏实体（隐藏后回收到对象池）。对应 Unity 版本的 DelayHide。
        /// </summary>
        public virtual void DelayHide(float delay = 0f)
        {
            RunDelayed(delay, () => GameEntry.GetComponent<EntityComponent>().HideEntity(this));
        }

        /// <summary>
        /// 延迟隐藏实体节点（不回收实体本身）。对应 Unity 版本的 DelaySetActiveFalse。
        /// </summary>
        public virtual void DelaySetVisibleFalse(float delay = 0f)
        {
            RunDelayed(delay, () => Visible = false);
        }

        /// <summary>
        /// 释放实体数据。实体隐藏时自动调用，子类可重写以释放扩展数据。
        /// </summary>
        protected internal virtual void ReleaseData()
        {
            if (m_EntityData != null)
            {
                ReferencePool.Release(m_EntityData);
                m_EntityData = null;
            }
        }

        /// <summary>
        /// 延迟执行操作。实体被隐藏（OnHide）时自动取消未触发的延迟操作，
        /// 语义对应 Unity 版本的协程 + StopAllCoroutines。
        /// </summary>
        protected void RunDelayed(float delay, Action action)
        {
            if (action == null)
            {
                return;
            }

            if (delay <= 0f || !IsInsideTree())
            {
                action();
                return;
            }

            int generation = m_DelayGeneration;
            GetTree().CreateTimer(delay).Timeout += () =>
            {
                // 代数不匹配说明计时期间实体已被隐藏/回收，取消执行；
                // 若节点本身已释放，引擎会自动断开信号连接，不会执行到这里。
                if (generation != m_DelayGeneration)
                {
                    return;
                }

                action();
            };
        }

        // ── 供子类重写的虚方法（对应 Unity EntityLogic）──────────────────────

        /// <summary>实体初始化（仅在首次从池中取出时调用）。</summary>
        protected virtual void OnInit(bool isNewInstance, object userData) { }

        /// <summary>实体显示（每次从对象池取出均调用）。</summary>
        protected virtual void OnShow(object userData) { }

        /// <summary>实体隐藏（返回对象池前调用）。</summary>
        protected virtual void OnHide(bool isShutdown, object userData) { }

        /// <summary>实体回收（已回到对象池）。</summary>
        protected virtual void OnRecycle() { }

        /// <summary>实体每帧更新。</summary>
        protected virtual void OnUpdate(float elapseSeconds, float realElapseSeconds) { }

        /// <summary>子实体附加到本实体。</summary>
        protected virtual void OnAttached(EntityLogic childEntity, object userData) { }

        /// <summary>子实体从本实体解除。</summary>
        protected virtual void OnDetached(EntityLogic childEntity, object userData) { }

        /// <summary>本实体附加到父实体。</summary>
        protected virtual void OnAttachTo(EntityLogic parentEntity, object userData) { }

        /// <summary>本实体从父实体解除。</summary>
        protected virtual void OnDetachFrom(EntityLogic parentEntity, object userData) { }
    }
}
