using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class MovingPlatform : MonoBehaviour
{
    [Header("Lo trinh di chuyen")]
    [SerializeField] Transform[] waypoints;
    [SerializeField] float moveSpeed = 3f;
    [SerializeField] float waitAtPoint = 0.25f;
    [SerializeField] LayerMask passengerLayer;

    readonly List<Vector3> _worldPoints = new List<Vector3>();
    Transform _passengerAnchor;
    int _currentIndex;
    float _waitTimer;

    void Reset()
    {
        int pLayer = LayerMask.NameToLayer("Player");
        if (pLayer >= 0) passengerLayer = 1 << pLayer;
    }

    void Awake()
    {
        if (passengerLayer.value == 0)
        {
            int pLayer = LayerMask.NameToLayer("Player");
            if (pLayer >= 0) passengerLayer = 1 << pLayer;
        }

        // Tao anchor ty le (1,1,1) de Player khong bi bien dang scale khi SetParent
        var anchorObj = new GameObject("PassengerAnchor");
        _passengerAnchor = anchorObj.transform;
        _passengerAnchor.SetParent(transform, false);
        UpdateAnchorInverseScale();
    }

    void Start()
    {
        _worldPoints.Clear();
        if (waypoints != null)
        {
            foreach (var wp in waypoints)
            {
                if (wp != null)
                    _worldPoints.Add(wp.position);
            }
        }
    }

    void FixedUpdate()
    {
        if (_worldPoints.Count < 2) return;

        if (_waitTimer > 0f)
        {
            _waitTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector3 target = _worldPoints[_currentIndex];
        transform.position = Vector3.MoveTowards(
            transform.position, target, moveSpeed * Time.fixedDeltaTime);

        if (Vector3.Distance(transform.position, target) <= 0.01f)
        {
            transform.position = target;
            _currentIndex = (_currentIndex + 1) % _worldPoints.Count;
            _waitTimer = waitAtPoint;
        }
    }

    void OnDisable()
    {
        if (_passengerAnchor == null) return;
        for (int i = _passengerAnchor.childCount - 1; i >= 0; i--)
            _passengerAnchor.GetChild(i).SetParent(null, true);
    }

    void OnCollisionEnter2D(Collision2D collision) => TryAttachPassenger(collision);
    void OnCollisionStay2D(Collision2D collision) => TryAttachPassenger(collision);

    void TryAttachPassenger(Collision2D collision)
    {
        if (_passengerAnchor == null || collision.collider == null) return;
        if (!IsPassenger(collision.gameObject)) return;

        Transform passenger = collision.rigidbody != null
            ? collision.rigidbody.transform
            : collision.transform;

        if (passenger.parent == _passengerAnchor) return;

        // Chi gan parent khi Player dung tren mat buc (normal huong tu tren xuong buc)
        for (int i = 0; i < collision.contactCount; i++)
        {
            if (collision.GetContact(i).normal.y < -0.5f)
            {
                UpdateAnchorInverseScale();
                passenger.SetParent(_passengerAnchor, true);
                return;
            }
        }
    }

    void OnCollisionExit2D(Collision2D collision)
    {
        if (!gameObject.activeInHierarchy || _passengerAnchor == null) return;
        if (!IsPassenger(collision.gameObject)) return;

        Transform passenger = collision.rigidbody != null
            ? collision.rigidbody.transform
            : collision.transform;

        if (passenger.parent == _passengerAnchor)
            passenger.SetParent(null, true);
    }

    bool IsPassenger(GameObject obj)
    {
        return passengerLayer.value == 0 || (passengerLayer.value & (1 << obj.layer)) != 0;
    }

    void UpdateAnchorInverseScale()
    {
        if (_passengerAnchor == null) return;
        Vector3 s = transform.lossyScale;
        _passengerAnchor.localScale = new Vector3(
            Mathf.Abs(s.x) > 0.0001f ? 1f / s.x : 1f,
            Mathf.Abs(s.y) > 0.0001f ? 1f / s.y : 1f,
            Mathf.Abs(s.z) > 0.0001f ? 1f / s.z : 1f
        );
    }

    void OnDrawGizmosSelected()
    {
        if (waypoints == null || waypoints.Length < 2) return;
        Gizmos.color = Color.cyan;
        for (int i = 0; i < waypoints.Length; i++)
        {
            Transform a = waypoints[i];
            Transform b = waypoints[(i + 1) % waypoints.Length];
            if (a != null && b != null)
            {
                Gizmos.DrawWireSphere(a.position, 0.15f);
                Gizmos.DrawLine(a.position, b.position);
            }
        }
    }
}
