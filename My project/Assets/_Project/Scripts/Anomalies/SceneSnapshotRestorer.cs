using System.Collections.Generic;
using UnityEngine;
using EndlessHallway.Interaction;

namespace EndlessHallway.Anomalies
{
    /// <summary>
    /// Centralized snapshot and restoration registry guaranteeing every anomaly cleanly reverts
    /// transforms, visibility, shared materials, door/elevator states, inspectable copy,
    /// and destroys temporary objects without cumulative drift across repeated loops.
    /// </summary>
    public sealed class SceneSnapshotRestorer
    {
        private sealed class TransformSnapshot
        {
            public Transform Target;
            public Transform OriginalParent;
            public Vector3 LocalPosition;
            public Quaternion LocalRotation;
            public Vector3 LocalScale;
            public bool ActiveSelf;
        }

        private sealed class RendererSnapshot
        {
            public Renderer Target;
            public Material[] SharedMaterials;
            public bool Enabled;
        }

        private sealed class DoorSnapshot
        {
            public InteractableDoor Door;
            public bool IsOpen;
        }

        private sealed class ElevatorSnapshot
        {
            public InteractableElevator Elevator;
            public bool IsOpen;
        }

        private sealed class InspectableSnapshot
        {
            public InspectableProp Prop;
            public string PropName;
            public string Message;
        }

        private sealed class PhysicsAddedRecord
        {
            public GameObject Target;
            public Rigidbody AddedRigidbody;
            public Collider AddedCollider;
        }

        private readonly Dictionary<Transform, TransformSnapshot> _transforms = new Dictionary<Transform, TransformSnapshot>();
        private readonly Dictionary<Renderer, RendererSnapshot> _renderers = new Dictionary<Renderer, RendererSnapshot>();
        private readonly Dictionary<InteractableDoor, DoorSnapshot> _doors = new Dictionary<InteractableDoor, DoorSnapshot>();
        private readonly Dictionary<InteractableElevator, ElevatorSnapshot> _elevators = new Dictionary<InteractableElevator, ElevatorSnapshot>();
        private readonly Dictionary<InspectableProp, InspectableSnapshot> _inspectables = new Dictionary<InspectableProp, InspectableSnapshot>();
        private readonly List<PhysicsAddedRecord> _physicsRecords = new List<PhysicsAddedRecord>();
        private readonly List<GameObject> _temporaryObjects = new List<GameObject>();

        public int SnapshotCount =>
            _transforms.Count + _renderers.Count + _doors.Count + _elevators.Count + _inspectables.Count;

        public void CaptureTransform(GameObject go)
        {
            if (go == null) return;
            Transform t = go.transform;
            if (_transforms.ContainsKey(t)) return;

            _transforms[t] = new TransformSnapshot
            {
                Target = t,
                OriginalParent = t.parent,
                LocalPosition = t.localPosition,
                LocalRotation = t.localRotation,
                LocalScale = t.localScale,
                ActiveSelf = go.activeSelf
            };
        }

        public void CaptureRenderer(Renderer r)
        {
            if (r == null || _renderers.ContainsKey(r)) return;

            Material[] src = r.sharedMaterials;
            Material[] copy = new Material[src.Length];
            for (int i = 0; i < src.Length; i++) copy[i] = src[i];

            _renderers[r] = new RendererSnapshot
            {
                Target = r,
                SharedMaterials = copy,
                Enabled = r.enabled
            };
        }

        public void CaptureDoor(InteractableDoor door)
        {
            if (door == null || _doors.ContainsKey(door)) return;

            _doors[door] = new DoorSnapshot
            {
                Door = door,
                IsOpen = door.IsOpen
            };
        }

        public void CaptureElevator(InteractableElevator elevator)
        {
            if (elevator == null || _elevators.ContainsKey(elevator)) return;

            _elevators[elevator] = new ElevatorSnapshot
            {
                Elevator = elevator,
                IsOpen = elevator.IsOpen
            };
        }

        public void CaptureInspectable(InspectableProp prop)
        {
            if (prop == null || _inspectables.ContainsKey(prop)) return;

            _inspectables[prop] = new InspectableSnapshot
            {
                Prop = prop,
                PropName = prop.PropName,
                Message = prop.InspectionMessage
            };
        }

        public void RegisterAddedPhysics(GameObject go, Rigidbody rb, Collider col)
        {
            _physicsRecords.Add(new PhysicsAddedRecord
            {
                Target = go,
                AddedRigidbody = rb,
                AddedCollider = col
            });
        }

        public void RegisterTemporaryObject(GameObject go)
        {
            if (go != null && !_temporaryObjects.Contains(go))
            {
                _temporaryObjects.Add(go);
            }
        }

        public void RestoreAll()
        {
            for (int i = _physicsRecords.Count - 1; i >= 0; i--)
            {
                PhysicsAddedRecord rec = _physicsRecords[i];
                if (rec.AddedRigidbody != null) Object.Destroy(rec.AddedRigidbody);
                if (rec.AddedCollider != null) Object.Destroy(rec.AddedCollider);
            }
            _physicsRecords.Clear();

            for (int i = _temporaryObjects.Count - 1; i >= 0; i--)
            {
                if (_temporaryObjects[i] != null)
                {
                    Object.Destroy(_temporaryObjects[i]);
                }
            }
            _temporaryObjects.Clear();

            foreach (KeyValuePair<Transform, TransformSnapshot> kvp in _transforms)
            {
                TransformSnapshot s = kvp.Value;
                if (s.Target == null) continue;
                if (s.Target.parent != s.OriginalParent)
                {
                    s.Target.SetParent(s.OriginalParent, false);
                }
                s.Target.localPosition = s.LocalPosition;
                s.Target.localRotation = s.LocalRotation;
                s.Target.localScale = s.LocalScale;
                s.Target.gameObject.SetActive(s.ActiveSelf);
            }

            foreach (KeyValuePair<Renderer, RendererSnapshot> kvp in _renderers)
            {
                RendererSnapshot r = kvp.Value;
                if (r.Target == null) continue;
                r.Target.sharedMaterials = r.SharedMaterials;
                r.Target.enabled = r.Enabled;
            }

            foreach (KeyValuePair<InteractableDoor, DoorSnapshot> kvp in _doors)
            {
                if (kvp.Value.Door != null)
                {
                    kvp.Value.Door.SetOpenState(kvp.Value.IsOpen, true);
                }
            }

            foreach (KeyValuePair<InteractableElevator, ElevatorSnapshot> kvp in _elevators)
            {
                if (kvp.Value.Elevator != null)
                {
                    kvp.Value.Elevator.SetOpenState(kvp.Value.IsOpen, true);
                }
            }

            foreach (KeyValuePair<InspectableProp, InspectableSnapshot> kvp in _inspectables)
            {
                InspectableSnapshot snap = kvp.Value;
                if (snap.Prop != null)
                {
                    snap.Prop.SetInspectionContent(snap.PropName, snap.Message);
                }
            }
        }
    }
}
