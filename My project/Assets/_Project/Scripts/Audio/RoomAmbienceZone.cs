using UnityEngine;

namespace EndlessHallway.Audio
{
    /// <summary>
    /// Spatial audio zone describing a specific hotel wing or room (Lobby, Corridor, Guest Room, Attic)
    /// so AudioManager transitions room-specific ambient textures smoothly as the player explores.
    /// </summary>
    public class RoomAmbienceZone : MonoBehaviour
    {
        [SerializeField] private string zoneName = "Zone";
        [SerializeField] private HotelAudioZoneType zoneType = HotelAudioZoneType.Corridor;
        [SerializeField] private Vector3 boundsSize = new Vector3(6f, 3.5f, 6f);
        [SerializeField, Range(0.2f, 2f)] private float volumeScale = 1.0f;

        public string ZoneName => string.IsNullOrWhiteSpace(zoneName) ? name : zoneName;
        public HotelAudioZoneType ZoneType => zoneType;
        public Vector3 BoundsSize => boundsSize;
        public float VolumeScale => volumeScale;

        public void Configure(string displayName, HotelAudioZoneType type, Vector3 size, float volScale = 1.0f)
        {
            zoneName = displayName;
            zoneType = type;
            boundsSize = new Vector3(Mathf.Max(0.5f, size.x), Mathf.Max(0.5f, size.y), Mathf.Max(0.5f, size.z));
            volumeScale = Mathf.Clamp(volScale, 0.2f, 2f);
        }

        public bool ContainsWorldPosition(Vector3 worldPos)
        {
            Vector3 local = transform.InverseTransformPoint(worldPos);
            Vector3 half = boundsSize * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }
    }
}
