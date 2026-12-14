using System;
using System.Collections.Generic;
using UnityEngine;
using ValetNgebut.World;

namespace ValetNgebut.Entities
{
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarAutopilot : MonoBehaviour
    {
        [Header("Navigation & Spline")]
        [SerializeField] private float autopilotSpeed = 2.8f;
        [SerializeField] private float turnRateDegPerSec = 240f;
        [SerializeField] private int curveSubdivisions = 14;

        [Header("Obstacle Avoidance & Anti-Stuck")]
        [SerializeField] private float forwardSensorDistance = 0.50f;
        [SerializeField] private float bypassLaneX = -5.85f;
        [SerializeField] private float exitUnblockTimeoutSec = 1.4f;

        private Rigidbody2D _rb;
        private Collider2D _selfCollider;
        private readonly List<Vector2> _routePoints = new List<Vector2>();
        private readonly List<float> _arcLengths = new List<float>();
        private readonly List<Collider2D> _ignoredExitColliders = new List<Collider2D>();

        private Transform _finalTarget;
        private float? _finalRotationZ;
        private float _totalSplineLength;
        private float _splineDistance;
        private float _currentSpeed;
        private float _blockedTimer;
        private bool _brakeOnArrival;
        private bool _isActive;
        private Action _onCompleted;

        public bool IsActive => _isActive;
        public bool IsBrakingForObstacle { get; private set; }
        public bool IsReversing { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _selfCollider = GetComponent<Collider2D>();
        }

        public void FollowPath(WaypointPath path, Transform finalTarget, Action onCompleted, float? finalRotationZ = null, bool brakeOnArrival = false)
        {
            BeginRoute(finalTarget, finalRotationZ, onCompleted, brakeOnArrival);
            RebuildRoutePoints(path, finalTarget);
        }

        /// <summary>
        /// Follows a spline through custom control points (e.g., entry path + curved lobby queue slots).
        /// </summary>
        public void FollowControlPoints(IReadOnlyList<Vector2> controlPoints, Transform finalTarget, Action onCompleted, float? finalRotationZ = null, bool brakeOnArrival = false)
        {
            BeginRoute(finalTarget, finalRotationZ, onCompleted, brakeOnArrival);
            BuildCatmullRomRoute(controlPoints);
        }

        /// <summary>
        /// Smoothly updates the final slot destination while already moving along an entry/queue spline.
        /// </summary>
        public void UpdateFinalTarget(Transform newFinalTarget, Action onCompleted = null, float? newFinalRotationZ = null)
        {
            _finalTarget = newFinalTarget;
            if (onCompleted != null) _onCompleted = onCompleted;
            if (newFinalRotationZ.HasValue) _finalRotationZ = newFinalRotationZ;

            if (newFinalTarget != null)
            {
                if (_isActive && _routePoints.Count > 1)
                {
                    // Re-route cleanly along remaining curve from current position to new slot
                    var remaining = new List<Vector2> { _rb != null ? _rb.position : (Vector2)transform.position };
                    int startIdx = FindClosestRouteIndex(remaining[0]);
                    int step = Mathf.Max(1, curveSubdivisions / 2);
                    for (int i = startIdx + step; i < _routePoints.Count - 1; i += step)
                    {
                        if (Vector2.Distance(_routePoints[i], newFinalTarget.position) > 0.35f)
                            remaining.Add(_routePoints[i]);
                    }
                    remaining.Add(newFinalTarget.position);
                    BuildCatmullRomRoute(remaining);
                }
                else if (!_isActive)
                {
                    FollowPath(null, newFinalTarget, _onCompleted, _finalRotationZ);
                }
            }
        }

        /// <summary>
        /// Rage-quit exit AI: checks ahead for queued cars; if blocked, pulls out smoothly on a parallel
        /// Catmull-Rom curve into open asphalt before rejoining the exit spline.
        /// </summary>
        public void FollowExitWithOvertake(WaypointPath exitPath, Action onCompleted)
        {
            BeginRoute(null, null, onCompleted);

            Vector2 start = transform.position;
            Vector2 checkDir = Vector2.down;

            if (HasCarInDirection(start, checkDir, 1.55f))
            {
                float pullOutX = Mathf.Max(start.x + 0.88f, bypassLaneX);
                var control = new List<Vector2>
                {
                    start,
                    new Vector2(Mathf.Lerp(start.x, pullOutX, 0.65f), start.y - 0.55f),
                    new Vector2(pullOutX, start.y - 1.25f),
                    new Vector2(pullOutX, Mathf.Min(start.y - 2.35f, -2.25f))
                };

                if (exitPath != null)
                {
                    for (int i = 0; i < exitPath.Count; i++)
                    {
                        Vector2 wp = exitPath.GetPoint(i);
                        if (wp.x < pullOutX - 0.1f && wp.y > -3.4f)
                            continue;
                        control.Add(wp);
                    }
                }

                BuildCatmullRomRoute(control);
            }
            else
            {
                RebuildRoutePoints(exitPath, null);
            }
        }

        /// <summary>
        /// Customer Pick-Up exit AI: if given a full custom roundabout spline (7+ waypoints),
        /// joins the nearest forward point along it smoothly; otherwise uses legacy roundabout loop.
        /// </summary>
        public void FollowExitSmart(WaypointPath exitPath, Action onCompleted)
        {
            if (exitPath == null || exitPath.Count == 0)
            {
                FollowPath(exitPath, null, onCompleted);
                return;
            }

            if (exitPath.Count >= 7)
            {
                BeginRoute(null, null, onCompleted);
                Vector2 startPos = transform.position;
                int bestIdx = 0;
                float bestScore = float.MaxValue;
                for (int i = 0; i < exitPath.Count - 2; i++)
                {
                    Vector2 wp = exitPath.GetPoint(i);
                    float d = Vector2.Distance(startPos, wp);
                    Vector2 segDir = (exitPath.GetPoint(i + 1) - wp).normalized;
                    Vector2 toWp = (wp - startPos);
                    // Prefer waypoints slightly ahead along the path rather than behind the car
                    float behindPenalty = (toWp.sqrMagnitude > 0.04f && Vector2.Dot(toWp.normalized, segDir) < -0.25f) ? 2.5f : 0f;
                    float score = d + behindPenalty;
                    if (score < bestScore)
                    {
                        bestScore = score;
                        bestIdx = i;
                    }
                }

                var customCtrl = new List<Vector2> { startPos };
                for (int i = bestIdx; i < exitPath.Count; i++)
                {
                    Vector2 wp = exitPath.GetPoint(i);
                    if (Vector2.Distance(customCtrl[customCtrl.Count - 1], wp) > 0.15f)
                        customCtrl.Add(wp);
                }
                BuildCatmullRomRoute(customCtrl);
                return;
            }

            Vector2 toExit0 = exitPath.GetPoint(0) - (Vector2)transform.position;
            float forwardDot = Vector2.Dot(transform.up, toExit0.normalized);
            if (forwardDot >= 0f)
            {
                FollowPath(exitPath, null, onCompleted);
                return;
            }

            BeginRoute(null, null, onCompleted);
            Vector2 start = transform.position;
            List<Vector2> control;

            if (exitPath.GetPoint(0).y > 1.5f)
            {
                // Upper PickUpZone: smooth turnaround in the wide top-left roundabout plaza toward MainRoad Southbound
                control = new List<Vector2>
                {
                    start,
                    new Vector2(Mathf.Min(start.x - 0.9f, -4.35f), Mathf.Clamp(start.y + 0.25f, 2.95f, 3.55f)),
                    new Vector2(-5.25f, 2.75f),
                    new Vector2(-4.70f, 2.35f),
                    new Vector2(-3.30f, 2.80f)
                };
            }
            else
            {
                // Lower roundabout loop (supports legacy & PlayMode test exit path)
                control = new List<Vector2>
                {
                    start,
                    new Vector2(Mathf.Min(start.x - 0.3f, -3.75f), Mathf.Max(start.y + 1.15f, 2.15f)),
                    new Vector2(-5.55f, 2.35f),
                    new Vector2(-6.15f, 0.35f),
                    new Vector2(-5.75f, -2.35f),
                    new Vector2(-4.20f, -3.55f)
                };
            }

            for (int i = 0; i < exitPath.Count; i++)
            {
                Vector2 wp = exitPath.GetPoint(i);
                if (exitPath.GetPoint(0).y <= 1.5f && i == 0 && wp.y > -2.5f) continue;
                control.Add(wp);
            }

            BuildCatmullRomRoute(control);
        }

        /// <summary>
        /// Exit AI for cars leaving a parking slot (e.g., PickUp guest rage-quit):
        /// pulls into the nearest open aisle (Top or Bottom), heads west to MainRoad, and exits South.
        /// </summary>
        public void FollowParkingLotExit(Action onCompleted)
        {
            BeginRoute(null, null, onCompleted);

            Vector2 start = transform.position;
            bool useTopAisle = start.y >= 0.0f;
            float aisleY = useTopAisle ? 2.95f : -3.20f;
            float connectorY = useTopAisle ? 3.45f : -3.05f;

            var control = new List<Vector2>
            {
                start,
                new Vector2(Mathf.Clamp(start.x, 2.5f, 7.6f), aisleY),
                new Vector2(1.45f, connectorY),
                new Vector2(-0.10f, connectorY),
                new Vector2(-0.37f, useTopAisle ? 2.40f : -4.40f),
                new Vector2(-0.37f, -6.50f)
            };

            BuildCatmullRomRoute(control);
        }

        /// <summary>
        /// Drives a parked car from the parking lot to the waiting Pick-Up guest first,
        /// invokes onArrivedAtGuest (guest boards), and then exits via exitPath or parking lot exit.
        /// </summary>
        public void FollowParkingLotToGuestAndExit(Vector2 guestWorldPos, WaypointPath exitPath, Action onArrivedAtGuest, Action onCompleted)
        {
            Vector2 pickupStopPos = guestWorldPos + new Vector2(-0.65f, 0f);
            Action onReachedGuest = () =>
            {
                onArrivedAtGuest?.Invoke();
                if (exitPath != null && exitPath.Count > 0)
                    FollowExitSmart(exitPath, onCompleted);
                else
                    FollowParkingLotExit(onCompleted);
            };

            BeginRoute(null, null, onReachedGuest);

            Vector2 start = transform.position;
            bool useTopAisle = start.y >= 0.0f;
            float aisleY = useTopAisle ? 2.95f : -3.20f;
            float connectorY = useTopAisle ? 3.45f : -3.05f;

            var control = new List<Vector2> { start };
            if (start.x > 1.5f)
            {
                control.Add(new Vector2(Mathf.Clamp(start.x, 2.5f, 7.6f), aisleY));
                control.Add(new Vector2(1.45f, connectorY));
                control.Add(new Vector2(-0.10f, connectorY));
            }

            control.Add(new Vector2(-2.10f, useTopAisle ? 2.65f : -2.20f));
            control.Add(pickupStopPos);

            BuildCatmullRomRoute(control);
        }

        public void StopAutopilot()
        {
            _isActive = false;
            _currentSpeed = 0f;
            _blockedTimer = 0f;
            IsBrakingForObstacle = false;
            IsReversing = false;
            _onCompleted = null;
            RestoreIgnoredCollisions();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }

        private void OnDestroy()
        {
            RestoreIgnoredCollisions();
        }

        private void BeginRoute(Transform finalTarget, float? finalRotationZ, Action onCompleted, bool brakeOnArrival = false)
        {
            _finalTarget = finalTarget;
            _finalRotationZ = finalRotationZ;
            _onCompleted = onCompleted;
            _splineDistance = 0f;
            _blockedTimer = 0f;
            _brakeOnArrival = brakeOnArrival || finalTarget != null;
            _isActive = true;
            IsBrakingForObstacle = false;
            IsReversing = false;
            RestoreIgnoredCollisions();
            if (_rb != null) _rb.bodyType = RigidbodyType2D.Kinematic;
        }

        private void FixedUpdate()
        {
            if (!_isActive || _rb == null) return;

            if (_routePoints.Count == 0 || _totalSplineLength <= 0.001f)
            {
                FinishRoute();
                return;
            }

            // Refresh final endpoint if linked to a moving target transform
            if (_finalTarget != null && _routePoints.Count > 1)
            {
                Vector2 end = _finalTarget.position;
                if (Vector2.Distance(_routePoints[_routePoints.Count - 1], end) > 0.05f)
                {
                    _routePoints[_routePoints.Count - 1] = end;
                    RecomputeArcLengths();
                }
            }

            float remainingDist = Mathf.Max(0f, _totalSplineLength - _splineDistance);
            if (remainingDist <= 0.04f)
            {
                _rb.MovePosition(_routePoints[_routePoints.Count - 1]);
                if (_finalRotationZ.HasValue)
                {
                    float remainingRot = Mathf.Abs(Mathf.DeltaAngle(_rb.rotation, _finalRotationZ.Value));
                    if (remainingRot > 1.0f)
                    {
                        float settleStep = Mathf.Min(turnRateDegPerSec, 180f) * Time.fixedDeltaTime;
                        _rb.MoveRotation(Mathf.MoveTowardsAngle(_rb.rotation, _finalRotationZ.Value, settleStep));
                        return;
                    }
                }
                FinishRoute();
                return;
            }

            // Sample spline tangent ahead so forward sensor curves along bends
            Vector2 currentTangent = SampleSplineTangent(_splineDistance);
            Vector2 aheadTangent = SampleSplineTangent(Mathf.Min(_totalSplineLength, _splineDistance + 0.50f));
            Vector2 sensorDir = Vector2.Lerp(currentTangent, aheadTangent, 0.5f).normalized;
            if (sensorDir.sqrMagnitude < 0.0001f) sensorDir = transform.up;

            bool blocked = HasObstacleAhead(sensorDir, out Collider2D blockingCol);

            // Anti-deadlock: exiting cars unblock against vehicles or Player; incoming/queueing cars unblock against NPCCar or Leaving cars
            int npcLayer = LayerMask.NameToLayer("NPCCar");
            int playerLayer = LayerMask.NameToLayer("Player");
            bool blockedByNpc = blockingCol != null && npcLayer >= 0 && blockingCol.gameObject.layer == npcLayer;
            bool blockedByPlayer = blockingCol != null && playerLayer >= 0 && blockingCol.gameObject.layer == playerLayer;
            var blockerSm = blockingCol != null ? blockingCol.GetComponentInParent<CarStateMachine>() : null;
            bool blockedByLeaving = blockerSm != null && blockerSm.CurrentState == ValetNgebut.Data.CarState.Leaving;
            bool canAntiDeadlock = _finalTarget == null || blockedByNpc || blockedByLeaving;
            if (blocked && canAntiDeadlock)
            {
                _blockedTimer += Time.fixedDeltaTime;
                float timeout = (blockedByNpc || blockedByLeaving) ? Mathf.Min(exitUnblockTimeoutSec, 0.9f) : exitUnblockTimeoutSec;
                if (_blockedTimer >= timeout && blockingCol != null && _selfCollider != null && (IsVehicleCollider(blockingCol) || blockedByPlayer))
                {
                    Physics2D.IgnoreCollision(_selfCollider, blockingCol, true);
                    _ignoredExitColliders.Add(blockingCol);
                    blocked = HasObstacleAhead(sensorDir, out _);
                }
            }
            else if (!blocked)
            {
                _blockedTimer = 0f;
            }

            IsBrakingForObstacle = blocked;

            float tangentAngle = Mathf.Atan2(currentTangent.y, currentTangent.x) * Mathf.Rad2Deg - 90f;
            if (_finalRotationZ.HasValue && remainingDist < 0.85f)
            {
                float alignWeight = Mathf.InverseLerp(0.85f, 0.08f, remainingDist);
                tangentAngle = Mathf.LerpAngle(tangentAngle, _finalRotationZ.Value, alignWeight);
            }

            float angleErrorDeg = Mathf.DeltaAngle(_rb.rotation, tangentAngle);
            float cornerFactor = Mathf.Lerp(1.0f, 0.78f, Mathf.Clamp01(Mathf.Abs(angleErrorDeg) / 70f));
            float desiredSpeed = blocked
                ? 0f
                : (_brakeOnArrival && remainingDist < 0.90f
                    ? Mathf.Lerp(0.55f, autopilotSpeed, remainingDist / 0.90f)
                    : autopilotSpeed * cornerFactor);

            float accelRate = blocked ? 14.0f : 6.0f;
            _currentSpeed = Mathf.MoveTowards(_currentSpeed, desiredSpeed, accelRate * Time.fixedDeltaTime);

            if (_currentSpeed > 0.005f)
            {
                float step = Mathf.Min(_currentSpeed * Time.fixedDeltaTime, remainingDist);
                _splineDistance += step;

                Vector2 splinePos = SampleSplinePosition(_splineDistance);
                Vector2 nextTangent = SampleSplineTangent(_splineDistance);
                float nextTargetAngle = Mathf.Atan2(nextTangent.y, nextTangent.x) * Mathf.Rad2Deg - 90f;

                float newRemaining = Mathf.Max(0f, _totalSplineLength - _splineDistance);
                if (_finalRotationZ.HasValue && newRemaining < 0.85f)
                {
                    float w = Mathf.InverseLerp(0.85f, 0.08f, newRemaining);
                    nextTargetAngle = Mathf.LerpAngle(nextTargetAngle, _finalRotationZ.Value, w);
                }

                // Clamp angular change per FixedUpdate so cars never snap rotation abruptly
                float maxAngleStep = Mathf.Min(turnRateDegPerSec, 220f) * Time.fixedDeltaTime;
                float nextRot = Mathf.MoveTowardsAngle(_rb.rotation, nextTargetAngle, maxAngleStep);
                _rb.MoveRotation(nextRot);

                // Smoothly lock onto spline rail (prevents jump if starting slightly offset)
                Vector2 nextPos = Vector2.Distance(_rb.position, splinePos) <= step * 2.5f + 0.05f
                    ? splinePos
                    : Vector2.MoveTowards(_rb.position, splinePos, step * 1.5f);
                _rb.MovePosition(nextPos);
            }
        }

        private void FinishRoute()
        {
            _isActive = false;
            _currentSpeed = 0f;
            _blockedTimer = 0f;
            IsBrakingForObstacle = false;
            IsReversing = false;
            RestoreIgnoredCollisions();
            if (_rb != null) _rb.linearVelocity = Vector2.zero;

            var cb = _onCompleted;
            _onCompleted = null;
            cb?.Invoke();
        }

        private bool HasObstacleAhead(Vector2 moveDir, out Collider2D blockingCol)
        {
            blockingCol = null;
            int mask = BuildObstacleMask(includePlayer: true, includeWalls: false);
            Vector2 origin = _rb.position + moveDir * 0.40f;
            float angle = Mathf.Atan2(moveDir.y, moveDir.x) * Mathf.Rad2Deg - 90f;

            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, new Vector2(0.46f, 0.22f), angle, moveDir, forwardSensorDistance, mask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == _selfCollider || col.isTrigger || col.transform.IsChildOf(transform))
                    continue;
                if (_ignoredExitColliders.Contains(col))
                    continue;
                blockingCol = col;
                return true;
            }
            return false;
        }

        private bool HasCarInDirection(Vector2 startPos, Vector2 dir, float distance)
        {
            int mask = BuildObstacleMask(includePlayer: false);
            Vector2 origin = startPos + dir * 0.55f;
            RaycastHit2D[] hits = Physics2D.BoxCastAll(origin, new Vector2(0.48f, 0.25f), 0f, dir, distance, mask);
            for (int i = 0; i < hits.Length; i++)
            {
                Collider2D col = hits[i].collider;
                if (col == null || col == _selfCollider || col.isTrigger || col.transform.IsChildOf(transform))
                    continue;
                return true;
            }
            return false;
        }

        private static bool IsVehicleCollider(Collider2D col)
        {
            int playerCar = LayerMask.NameToLayer("PlayerCar");
            int npcCar = LayerMask.NameToLayer("NPCCar");
            return col.gameObject.layer == playerCar || col.gameObject.layer == npcCar;
        }

        private void RestoreIgnoredCollisions()
        {
            if (_selfCollider == null || _ignoredExitColliders.Count == 0)
            {
                _ignoredExitColliders.Clear();
                return;
            }
            for (int i = 0; i < _ignoredExitColliders.Count; i++)
            {
                var c = _ignoredExitColliders[i];
                if (c != null) Physics2D.IgnoreCollision(_selfCollider, c, false);
            }
            _ignoredExitColliders.Clear();
        }

        private static int BuildObstacleMask(bool includePlayer, bool includeWalls = false)
        {
            int playerCar = LayerMask.NameToLayer("PlayerCar");
            int npcCar = LayerMask.NameToLayer("NPCCar");
            int player = LayerMask.NameToLayer("Player");
            int wall = LayerMask.NameToLayer("WallPillar");

            int mask = 0;
            if (playerCar >= 0) mask |= (1 << playerCar);
            if (npcCar >= 0) mask |= (1 << npcCar);
            if (includePlayer && player >= 0) mask |= (1 << player);
            if (includeWalls && wall >= 0) mask |= (1 << wall);
            return mask != 0 ? mask : ~0;
        }

        private void RebuildRoutePoints(WaypointPath path, Transform finalTarget)
        {
            var control = new List<Vector2>();

            if (path != null && path.Count > 0)
            {
                Vector2 cur = transform.position;
                if (Vector2.Distance(cur, path.GetPoint(0)) > 0.35f)
                    control.Add(cur);

                for (int i = 0; i < path.Count; i++)
                    control.Add(path.GetPoint(i));
            }
            else
            {
                control.Add(transform.position);
            }

            if (finalTarget != null)
            {
                Vector2 end = finalTarget.position;
                if (control.Count == 0 || Vector2.Distance(control[control.Count - 1], end) > 0.05f)
                    control.Add(end);
            }

            BuildCatmullRomRoute(control);
        }

        private void BuildCatmullRomRoute(IReadOnlyList<Vector2> control)
        {
            _routePoints.Clear();
            var dense = WaypointPath.BuildCatmullRomPoints(control, curveSubdivisions);
            _routePoints.AddRange(dense);
            RecomputeArcLengths();
            _splineDistance = 0f;
        }

        private void RecomputeArcLengths()
        {
            _arcLengths.Clear();
            _totalSplineLength = 0f;
            if (_routePoints.Count == 0) return;

            _arcLengths.Add(0f);
            for (int i = 1; i < _routePoints.Count; i++)
            {
                _totalSplineLength += Vector2.Distance(_routePoints[i - 1], _routePoints[i]);
                _arcLengths.Add(_totalSplineLength);
            }
        }

        private int FindClosestRouteIndex(Vector2 pos)
        {
            int bestIdx = 0;
            float bestDistSq = float.MaxValue;
            for (int i = 0; i < _routePoints.Count; i++)
            {
                float dSq = (_routePoints[i] - pos).sqrMagnitude;
                if (dSq < bestDistSq)
                {
                    bestDistSq = dSq;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private Vector2 SampleSplinePosition(float distance)
        {
            if (_routePoints.Count == 0) return transform.position;
            if (_routePoints.Count == 1 || distance <= 0f) return _routePoints[0];
            if (distance >= _totalSplineLength) return _routePoints[_routePoints.Count - 1];

            int idx = FindSegmentAtDistance(distance);
            float segStart = _arcLengths[idx];
            float segEnd = _arcLengths[idx + 1];
            float segLen = Mathf.Max(0.0001f, segEnd - segStart);
            float t = Mathf.Clamp01((distance - segStart) / segLen);
            return Vector2.Lerp(_routePoints[idx], _routePoints[idx + 1], t);
        }

        private Vector2 SampleSplineTangent(float distance)
        {
            if (_routePoints.Count < 2) return transform.up;
            float d0 = Mathf.Clamp(distance - 0.08f, 0f, _totalSplineLength);
            float d1 = Mathf.Clamp(distance + 0.08f, 0f, _totalSplineLength);
            if (d1 - d0 < 0.01f)
            {
                Vector2 dirEnd = _routePoints[_routePoints.Count - 1] - _routePoints[_routePoints.Count - 2];
                return dirEnd.sqrMagnitude > 0.0001f ? dirEnd.normalized : (Vector2)transform.up;
            }
            Vector2 delta = SampleSplinePosition(d1) - SampleSplinePosition(d0);
            return delta.sqrMagnitude > 0.0001f ? delta.normalized : (Vector2)transform.up;
        }

        private int FindSegmentAtDistance(float distance)
        {
            int lo = 0;
            int hi = _arcLengths.Count - 2;
            while (lo < hi)
            {
                int mid = (lo + hi + 1) >> 1;
                if (_arcLengths[mid] <= distance) lo = mid;
                else hi = mid - 1;
            }
            return lo;
        }
    }
}
