using UnityEngine;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Shared lightweight base for reversible anomaly handlers.
    /// </summary>
    public abstract class AnomalyHandlerBase : IAnomalyHandler
    {
        public abstract AnomalyId Id { get; }
        public bool IsActive { get; protected set; }

        public bool Activate(AnomalyExecutionContext context)
        {
            if (IsActive) return true;
            if (!OnActivate(context)) return false;
            IsActive = true;
            return true;
        }

        public virtual void Tick(AnomalyExecutionContext context, float deltaTime)
        {
        }

        public void Restore(AnomalyExecutionContext context)
        {
            if (!IsActive) return;
            OnRestore(context);
            IsActive = false;
        }

        protected abstract bool OnActivate(AnomalyExecutionContext context);
        protected virtual void OnRestore(AnomalyExecutionContext context) { }

        protected static GameObject FindSceneObject(string name)
        {
            return string.IsNullOrEmpty(name) ? null : GameObject.Find(name);
        }
    }
}
