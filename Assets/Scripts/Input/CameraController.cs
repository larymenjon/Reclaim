using UnityEngine;
using UnityEngine.InputSystem;

namespace Reclaim.Input
{
    /// <summary>
    /// Câmera de estratégia: WASD, setas e a borda da tela movem (Shift acelera), Q/E e botão do meio giram e inclinam,
    /// roda do mouse dá zoom com inclinação automática. Respeita os limites do terreno.
    /// Usa tempo não escalado para continuar funcionando com o jogo pausado.
    /// </summary>
    [DisallowMultipleComponent]
    public class CameraController : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private Camera targetCamera;

        [Header("Planar Movement")]
        [SerializeField] private float moveSensitivity = 50f;
        [SerializeField] private float edgeScrollSensitivity = 50f;
        [SerializeField] private int edgeSizePixels = 18;
        [SerializeField] private float moveAcceleration = 150f;
        [SerializeField] private float moveDeceleration = 180f;
        [SerializeField] private float keyboardAccelerationMultiplier = 1.5f;
        [SerializeField] private float directionChangeBoost = 1.2f;
        [SerializeField] private bool speedScalesWithZoom = true;
        [SerializeField] private float minZoomMoveMultiplier = 0.5f;
        [SerializeField] private float maxZoomMoveMultiplier = 1.5f;
        [SerializeField] private float edgeSpeedMultiplier = 0.35f;
        [SerializeField] private float edgeRampExponent = 2f;
        [Tooltip("Multiplicador de velocidade enquanto Shift está pressionado.")]
        [SerializeField, Min(1f)] private float fastMoveMultiplier = 2f;

        [Header("Zoom")]
        [SerializeField] private float zoomSensitivity = 0.75f;
        [SerializeField] private float zoomAcceleration = 12f;
        [SerializeField] private float zoomDeceleration = 16f;
        [SerializeField] private float zoomSmoothTime = 0.2f;
        [SerializeField] private float maxZoomSpeed = 4f;
        [SerializeField] private float minZoomDistance = 4f;
        [SerializeField] private float maxZoomDistance = 65f;
        [Tooltip("Abaixo desta distância cada passo da roda anda menos, para o zoom fechado ficar fino.")]
        [SerializeField, Min(1f)] private float fineZoomDistance = 40f;
        [SerializeField] private bool zoomTowardMouse = true;
        [SerializeField] private float zoomToMouseInfluence = 0.15f;
        [SerializeField] private LayerMask groundRaycastMask = ~0;
        [SerializeField] private float fallbackGroundHeight = 0f;
        [SerializeField, Min(0f)] private float minimumCameraHeightAboveGround = 1.5f;
        [SerializeField] private bool placeRigAtBoundsCenterOnAwake = true;

        [Header("Rotation & Auto-Pitch")]
        [SerializeField] private float yawSensitivity = 220f;
        [SerializeField] private float keyboardYawSensitivity = 120f;
        [SerializeField] private float minPitch = 35f;
        [SerializeField] private float maxPitch = 82f;
        [Tooltip("Quanto o jogador pode inclinar a câmera à mão (arrastando o botão do meio para cima ou para baixo), em graus.")]
        [SerializeField, Min(0f)] private float manualPitchRange = 25f;
        [SerializeField] private float pitchDragSensitivity = 8f;
        [SerializeField] private float rotationSmoothTime = 0.1f;
        [SerializeField] private bool enableMiddleMouseOrbit = true;
        [SerializeField] private bool enableKeyboardRotation = true;

        [Header("Map Bounds")]
        [SerializeField] private bool useMapBounds = true;
        [SerializeField] private Terrain mapTerrain;
        [SerializeField] private bool autoBoundsFromTerrain = true;
        [SerializeField] private float boundsPadding = 2f;
        [SerializeField] private bool keepCameraViewInsideBounds = true;
        [SerializeField] private float cameraViewEdgePadding = 1.5f;
        [SerializeField] private bool useElasticEdgeResistance = true;
        [SerializeField] private float edgeResistanceDistance = 8f;
        [SerializeField] private float minEdgeSpeedFactor = 0.2f;
        [SerializeField] private Vector2 minBounds = new Vector2(-100f, -100f);
        [SerializeField] private Vector2 maxBounds = new Vector2(100f, 100f);

        private static readonly Vector3[] ViewportCorners =
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(1f, 0f, 0f),
            new Vector3(0f, 1f, 0f),
            new Vector3(1f, 1f, 0f)
        };

        private readonly Vector3[] _viewCornerHits = new Vector3[4];
        private Vector3 _targetRigPosition;
        private Vector3 _currentRigPosition;
        private Vector3 _currentPlanarVelocity;

        private float _targetYaw;
        private float _targetPitch;
        private float _manualPitchOffset;
        private float _currentYaw;
        private float _currentPitch;
        private float _yawVelocity;
        private float _pitchVelocity;

        private float _targetZoomDistance;
        private float _currentZoomDistance;
        private float _zoomDistanceVelocity;
        private float _zoomSpeed;
        private bool _useOrbitCameraMode;
        private bool _edgeScrollArmed;
        private Vector2? _firstPointerPosition;

        private void Awake()
        {
            if (cameraPivot == null && transform.childCount > 0) cameraPivot = transform.GetChild(0);
            if (targetCamera == null) targetCamera = GetComponentInChildren<Camera>();
            if (targetCamera == null) { enabled = false; return; }

            _useOrbitCameraMode = cameraPivot == null || targetCamera.transform == transform;

            _targetRigPosition = transform.position;
            _currentRigPosition = _targetRigPosition;
            _targetYaw = transform.eulerAngles.y;
            _currentYaw = _targetYaw;

            float initialZoom = _useOrbitCameraMode ? Mathf.Abs(transform.position.y) : Mathf.Abs(targetCamera.transform.localPosition.z);
            _targetZoomDistance = Mathf.Clamp(initialZoom, minZoomDistance, maxZoomDistance);
            _currentZoomDistance = _targetZoomDistance;
            float initialZoomT = Mathf.InverseLerp(minZoomDistance, maxZoomDistance, _targetZoomDistance);
            _targetPitch = Mathf.Lerp(minPitch, maxPitch, initialZoomT);
            _currentPitch = _targetPitch;

            ResolveTerrainReference();
            RefreshBoundsFromSurface();
            SnapInitialHeightsToGround();
        }

        private void Update()
        {
            float dt = UnityEngine.Time.unscaledDeltaTime;
            ProcessMovement(dt);
            ProcessRotation(dt);
            ProcessZoom(dt);
            ClampTargets();
            FollowGroundWithPivot();
            ApplySmoothedState(dt);
        }

        private void ProcessMovement(float deltaTime)
        {
            Vector2 keyboardInput = GetMoveInput();
            Vector2 edgeInput = GetEdgeScrollInput();
            bool hasKeyboardInput = keyboardInput.sqrMagnitude > 0.0001f;

            Vector2 weightedInput = keyboardInput + (edgeInput * edgeSpeedMultiplier);
            Vector2 desiredPlanarInput = Vector2.ClampMagnitude(weightedInput, 1f);

            Vector3 flatForward = transform.forward;
            flatForward.y = 0f;
            flatForward.Normalize();

            Vector3 flatRight = transform.right;
            flatRight.y = 0f;
            flatRight.Normalize();

            float zoomT = Mathf.InverseLerp(minZoomDistance, maxZoomDistance, _targetZoomDistance);
            float speedMultiplier = speedScalesWithZoom ? Mathf.Lerp(minZoomMoveMultiplier, maxZoomMoveMultiplier, zoomT) : 1f;

            float boost = PointerInput.KeyHeld(Key.LeftShift) || PointerInput.KeyHeld(Key.RightShift) ? fastMoveMultiplier : 1f;
            Vector3 desiredVelocity = (flatRight * desiredPlanarInput.x + flatForward * desiredPlanarInput.y) * moveSensitivity * speedMultiplier * boost;
            desiredVelocity = ApplyElasticEdgeResistance(desiredVelocity);

            float acceleration = desiredVelocity.sqrMagnitude > 0.0001f ? moveAcceleration : moveDeceleration;
            if (hasKeyboardInput && desiredVelocity.sqrMagnitude > 0.0001f)
            {
                acceleration *= keyboardAccelerationMultiplier;
            }

            if (_currentPlanarVelocity.sqrMagnitude > 0.0001f && desiredVelocity.sqrMagnitude > 0.0001f)
            {
                float alignment = Vector3.Dot(_currentPlanarVelocity.normalized, desiredVelocity.normalized);
                if (alignment < 0.35f)
                {
                    acceleration *= directionChangeBoost;
                }
            }

            _currentPlanarVelocity = Vector3.MoveTowards(_currentPlanarVelocity, desiredVelocity, acceleration * deltaTime);
            _targetRigPosition += _currentPlanarVelocity * deltaTime;
        }

        private void ProcessRotation(float deltaTime)
        {
            float yawDelta = 0f;
            if (enableMiddleMouseOrbit && PointerInput.MiddleHeld) yawDelta += PointerInput.Delta.x * yawSensitivity * deltaTime;
            if (enableKeyboardRotation) yawDelta += GetKeyboardYawInput() * keyboardYawSensitivity * deltaTime;

            _targetYaw += yawDelta;

            float zoomT = Mathf.InverseLerp(minZoomDistance, maxZoomDistance, _targetZoomDistance);
            if (enableMiddleMouseOrbit && PointerInput.MiddleHeld)
            {
                _manualPitchOffset = Mathf.Clamp(_manualPitchOffset - PointerInput.Delta.y * pitchDragSensitivity * deltaTime, -manualPitchRange, manualPitchRange);
            }

            _targetPitch = Mathf.Clamp(Mathf.Lerp(minPitch, maxPitch, zoomT) + _manualPitchOffset, minPitch - manualPitchRange, maxPitch);
        }

        private void ProcessZoom(float deltaTime)
        {
            float scrollDelta = GetScrollDeltaNormalized();
            if (Mathf.Approximately(scrollDelta, 0f)) _zoomSpeed = Mathf.MoveTowards(_zoomSpeed, 0f, zoomDeceleration * deltaTime);
            else _zoomSpeed += scrollDelta * zoomAcceleration;

            _zoomSpeed = Mathf.Clamp(_zoomSpeed, -maxZoomSpeed, maxZoomSpeed);

            float fineStep = Mathf.Clamp(_targetZoomDistance / fineZoomDistance, 0.1f, 1f);
            _targetZoomDistance -= _zoomSpeed * zoomSensitivity * fineStep;
            _targetZoomDistance = Mathf.Clamp(_targetZoomDistance, minZoomDistance, maxZoomDistance);

            if (zoomTowardMouse && !Mathf.Approximately(scrollDelta, 0f) && TryGetMouseGroundPoint(out Vector3 mouseGroundPoint))
            {
                Vector3 towardMouse = mouseGroundPoint - _targetRigPosition;
                towardMouse.y = 0f;
                float zoomT = 1f - Mathf.InverseLerp(minZoomDistance, maxZoomDistance, _targetZoomDistance);
                _targetRigPosition += towardMouse * (zoomToMouseInfluence * zoomT * Mathf.Abs(scrollDelta));
            }
        }

        private void ApplySmoothedState(float deltaTime)
        {
            _currentRigPosition = Vector3.Lerp(_currentRigPosition, _targetRigPosition, 1f - Mathf.Exp(-12f * deltaTime));
            _currentYaw = Mathf.SmoothDampAngle(_currentYaw, _targetYaw, ref _yawVelocity, rotationSmoothTime, Mathf.Infinity, deltaTime);
            _currentPitch = Mathf.SmoothDampAngle(_currentPitch, _targetPitch, ref _pitchVelocity, rotationSmoothTime, Mathf.Infinity, deltaTime);
            _currentZoomDistance = Mathf.SmoothDamp(_currentZoomDistance, _targetZoomDistance, ref _zoomDistanceVelocity, zoomSmoothTime, Mathf.Infinity, deltaTime);

            if (_useOrbitCameraMode)
            {
                Quaternion orbitRotation = Quaternion.Euler(_currentPitch, _currentYaw, 0f);
                transform.position = _currentRigPosition + (orbitRotation * Vector3.back * _currentZoomDistance);
                transform.rotation = orbitRotation;
            }
            else
            {
                transform.position = _currentRigPosition;
                transform.rotation = Quaternion.Euler(0f, _currentYaw, 0f);
                cameraPivot.localRotation = Quaternion.Euler(_currentPitch, 0f, 0f);

                Vector3 localCamPos = targetCamera.transform.localPosition;
                localCamPos.z = -_currentZoomDistance;
                targetCamera.transform.localPosition = localCamPos;
            }

            KeepCameraAboveGround(deltaTime);
        }

        private void ClampTargets()
        {
            if (!useMapBounds)
            {
                return;
            }

            GetEffectiveBounds(out float minX, out float maxX, out float minZ, out float maxZ);
            _targetRigPosition.x = Mathf.Clamp(_targetRigPosition.x, minX, maxX);
            _targetRigPosition.z = Mathf.Clamp(_targetRigPosition.z, minZ, maxZ);
        }

        // No modo órbita a câmera gira em volta de um ponto no chão, e o zoom é a distância até ele.
        // Antes o ponto ficava na altura inicial da câmera, e o zoom mínimo ainda parava lá no alto.
        private void FollowGroundWithPivot()
        {
            if (_useOrbitCameraMode)
            {
                _targetRigPosition.y = PivotGroundHeightAt(_targetRigPosition.x, _targetRigPosition.z);
            }
        }

        // Usa o terreno, quando há, para o ponto não pular em cima de telhados e moradores.
        private float PivotGroundHeightAt(float x, float z)
        {
            if (mapTerrain != null && mapTerrain.terrainData != null)
            {
                return mapTerrain.SampleHeight(new Vector3(x, 0f, z)) + mapTerrain.transform.position.y;
            }

            return SampleGroundHeightAt(x, z);
        }

        private Vector3 ApplyElasticEdgeResistance(Vector3 desiredVelocity)
        {
            if (!useMapBounds || !useElasticEdgeResistance)
            {
                return desiredVelocity;
            }

            GetEffectiveBounds(out float minX, out float maxX, out float minZ, out float maxZ);

            float xFactor = GetAxisEdgeResistanceFactor(_targetRigPosition.x, minX, maxX);
            float zFactor = GetAxisEdgeResistanceFactor(_targetRigPosition.z, minZ, maxZ);
            float factor = Mathf.Min(xFactor, zFactor);

            return desiredVelocity * factor;
        }

        private float GetAxisEdgeResistanceFactor(float value, float min, float max)
        {
            if (max <= min)
            {
                return minEdgeSpeedFactor;
            }

            float distanceToMin = value - min;
            float distanceToMax = max - value;
            float nearest = Mathf.Min(distanceToMin, distanceToMax);

            if (nearest <= 0f)
            {
                return minEdgeSpeedFactor;
            }

            if (nearest >= edgeResistanceDistance || edgeResistanceDistance <= 0f)
            {
                return 1f;
            }

            float t = Mathf.Clamp01(nearest / edgeResistanceDistance);
            return Mathf.Lerp(minEdgeSpeedFactor, 1f, t);
        }

        private void GetEffectiveBounds(out float minX, out float maxX, out float minZ, out float maxZ)
        {
            minX = minBounds.x;
            maxX = maxBounds.x;
            minZ = minBounds.y;
            maxZ = maxBounds.y;

            if (keepCameraViewInsideBounds && TryGetGroundViewExtents(out float halfWidth, out float halfHeight))
            {
                // Se a vista é maior que o mapa, ignora a margem naquele eixo em vez de travar a câmera no centro.
                float paddedMinX = minX + halfWidth + cameraViewEdgePadding;
                float paddedMaxX = maxX - halfWidth - cameraViewEdgePadding;
                if (paddedMinX <= paddedMaxX)
                {
                    minX = paddedMinX;
                    maxX = paddedMaxX;
                }

                float paddedMinZ = minZ + halfHeight + cameraViewEdgePadding;
                float paddedMaxZ = maxZ - halfHeight - cameraViewEdgePadding;
                if (paddedMinZ <= paddedMaxZ)
                {
                    minZ = paddedMinZ;
                    maxZ = paddedMaxZ;
                }
            }
        }

        private static Vector2 GetMoveInput()
        {
            Vector2 input = Vector2.zero;
            if (PointerInput.KeyHeld(Key.W) || PointerInput.KeyHeld(Key.UpArrow)) input.y += 1f;
            if (PointerInput.KeyHeld(Key.S) || PointerInput.KeyHeld(Key.DownArrow)) input.y -= 1f;
            if (PointerInput.KeyHeld(Key.D) || PointerInput.KeyHeld(Key.RightArrow)) input.x += 1f;
            if (PointerInput.KeyHeld(Key.A) || PointerInput.KeyHeld(Key.LeftArrow)) input.x -= 1f;
            return input;
        }

        // O Input System entrega a roda em passos grandes; 0.01 mantém a sensibilidade original do projeto.
        private static float GetScrollDeltaNormalized() => PointerInput.ScrollY * 0.01f;

        private Vector2 GetEdgeScrollInput()
        {
            Vector2 mouse = PointerInput.Position;
            // Até o mouse se mexer pela primeira vez o Input System informa (0, 0), que parece o canto
            // inferior esquerdo: sem isto a câmera escorrega até o canto do mapa logo ao abrir a partida.
            if (!_edgeScrollArmed)
            {
                if (_firstPointerPosition == null)
                {
                    _firstPointerPosition = mouse;
                }

                _edgeScrollArmed = (mouse - _firstPointerPosition.Value).sqrMagnitude > 4f;
                if (!_edgeScrollArmed)
                {
                    return Vector2.zero;
                }
            }

            if (!Application.isFocused || PointerInput.MiddleHeld || !IsInsideWindow(mouse))
            {
                return Vector2.zero;
            }

            float left = GetEdgeFactor(mouse.x, edgeSizePixels);
            float right = GetEdgeFactor(Screen.width - mouse.x, edgeSizePixels);
            float bottom = GetEdgeFactor(mouse.y, edgeSizePixels);
            float top = GetEdgeFactor(Screen.height - mouse.y, edgeSizePixels);

            return new Vector2(right - left, top - bottom) * (edgeScrollSensitivity / moveSensitivity);
        }

        private static bool IsInsideWindow(Vector2 mouse)
        {
            return mouse.x >= 0f && mouse.y >= 0f && mouse.x <= Screen.width && mouse.y <= Screen.height;
        }

        private float GetEdgeFactor(float distanceToEdge, float threshold)
        {
            if (threshold <= 0f || distanceToEdge > threshold)
            {
                return 0f;
            }

            float t = 1f - Mathf.Clamp01(distanceToEdge / threshold);
            return Mathf.Pow(t, edgeRampExponent);
        }

        private static float GetKeyboardYawInput()
        {
            if (PointerInput.KeyHeld(Key.Q)) return -1f;
            return PointerInput.KeyHeld(Key.E) ? 1f : 0f;
        }

        private bool TryGetMouseGroundPoint(out Vector3 point)
        {
            point = Vector3.zero;
            Ray ray = targetCamera.ScreenPointToRay(PointerInput.Position);
            if (Physics.Raycast(ray, out RaycastHit hit, 1000f, groundRaycastMask))
            {
                point = hit.point;
                return true;
            }
            return false;
        }

        private void ResolveTerrainReference()
        {
            if (mapTerrain == null) mapTerrain = FindAnyObjectByType<Terrain>();
        }

        private void RefreshBoundsFromSurface()
        {
            if (autoBoundsFromTerrain && mapTerrain != null)
            {
                Vector3 pos = mapTerrain.transform.position;
                Vector3 size = mapTerrain.terrainData.size;
                minBounds = new Vector2(pos.x + boundsPadding, pos.z + boundsPadding);
                maxBounds = new Vector2(pos.x + size.x - boundsPadding, pos.z + size.z - boundsPadding);
            }
        }

        private bool TryGetGroundViewExtents(out float halfWidth, out float halfHeight)
        {
            halfWidth = 0f;
            halfHeight = 0f;
            if (targetCamera == null)
            {
                return false;
            }

            Plane groundPlane = new Plane(Vector3.up, new Vector3(0f, SampleGroundHeightAt(_targetRigPosition.x, _targetRigPosition.z), 0f));
            for (int i = 0; i < ViewportCorners.Length; i++)
            {
                Ray ray = targetCamera.ViewportPointToRay(ViewportCorners[i]);
                if (!groundPlane.Raycast(ray, out float enter))
                {
                    return false;
                }

                _viewCornerHits[i] = ray.GetPoint(enter);
            }

            Vector3[] hits = _viewCornerHits;

            float minX = hits[0].x;
            float maxX = hits[0].x;
            float minZ = hits[0].z;
            float maxZ = hits[0].z;

            for (int i = 1; i < hits.Length; i++)
            {
                Vector3 p = hits[i];
                minX = Mathf.Min(minX, p.x);
                maxX = Mathf.Max(maxX, p.x);
                minZ = Mathf.Min(minZ, p.z);
                maxZ = Mathf.Max(maxZ, p.z);
            }

            halfWidth = (maxX - minX) * 0.5f;
            halfHeight = (maxZ - minZ) * 0.5f;
            return true;
        }

        private void SnapInitialHeightsToGround()
        {
            if (useMapBounds && placeRigAtBoundsCenterOnAwake)
            {
                GetEffectiveBounds(out float minX, out float maxX, out float minZ, out float maxZ);
                _targetRigPosition.x = (minX + maxX) * 0.5f;
                _targetRigPosition.z = (minZ + maxZ) * 0.5f;
                _currentRigPosition = _targetRigPosition;
            }

            if (_useOrbitCameraMode)
            {
                _targetRigPosition.y = PivotGroundHeightAt(_targetRigPosition.x, _targetRigPosition.z);
                _currentRigPosition = _targetRigPosition;

                Vector3 camPos = transform.position;
                float camGroundHeight = SampleGroundHeightAt(camPos.x, camPos.z);
                float minCamY = camGroundHeight + minimumCameraHeightAboveGround;
                if (camPos.y < minCamY)
                {
                    camPos.y = minCamY;
                    transform.position = camPos;
                }
            }
        }

        private void KeepCameraAboveGround(float deltaTime)
        {
            if (_useOrbitCameraMode)
            {
                Vector3 camPos = transform.position;
                float camGroundHeight = SampleGroundHeightAt(camPos.x, camPos.z);
                float minCamY = camGroundHeight + minimumCameraHeightAboveGround;
                // A posição sai do ponto no chão a cada quadro, então basta empurrar a câmera
                // para cima aqui, sem levantar o ponto junto.
                if (camPos.y < minCamY)
                {
                    camPos.y = minCamY;
                    transform.position = camPos;
                }
            }
        }

        private float SampleGroundHeightAt(float x, float z)
        {
            Vector3 origin = new Vector3(x, 5000f, z);
            if (Physics.Raycast(origin, Vector3.down, out RaycastHit hit, 10000f, groundRaycastMask))
            {
                return hit.point.y;
            }

            if (mapTerrain != null && mapTerrain.terrainData != null)
            {
                return mapTerrain.SampleHeight(new Vector3(x, 0f, z)) + mapTerrain.transform.position.y;
            }

            return fallbackGroundHeight;
        }
    }
}

