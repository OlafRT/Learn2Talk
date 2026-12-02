using UnityEngine;

namespace Learn2Talk.Communication
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class HingedExitDoor : MonoBehaviour
    {
        [SerializeField] private float closedY = 0;
        [SerializeField] private float openY = 120;
        [SerializeField, Min(1)] private float degreesPerSecond = 180;
        private Rigidbody body;
        private Vector3 closedEuler;
        private float angle;
        private bool wantsOpen;
        public float CurrentAngle => angle;
        public bool IsPassable => wantsOpen && Mathf.Abs(Mathf.DeltaAngle(angle, openY)) < .1f;
        private void Awake()
        {
            body = GetComponent<Rigidbody>(); body.isKinematic = true; body.useGravity = false;
            closedEuler = transform.localEulerAngles; closedEuler.y = closedY;
            angle = closedY; transform.localRotation = Quaternion.Euler(closedEuler);
        }
        public void SetOpen(bool open) { wantsOpen = open; }
        private void FixedUpdate()
        {
            angle = Mathf.MoveTowards(angle, wantsOpen ? openY : closedY, degreesPerSecond * Time.fixedDeltaTime);
            Vector3 euler = closedEuler; euler.y = angle;
            Quaternion rotation = Quaternion.Euler(euler);
            if (transform.parent != null) rotation = transform.parent.rotation * rotation;
            body.MoveRotation(rotation);
        }
    }
}
