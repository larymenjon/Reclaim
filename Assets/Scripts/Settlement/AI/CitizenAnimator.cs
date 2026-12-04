using System.Collections.Generic;
using UnityEngine;

namespace Reclaim.Settlement.AI
{
    /// <summary>
    /// Liga o estado do morador ao Animator do modelo, pelos nomes de parâmetro do CitizenAISettings.
    /// Parâmetro que o Animator não tem é ignorado, então qualquer controller funciona.
    /// Sem Animator (modelo simples), faz um balanço procedural ao andar para não parecer que desliza.
    /// </summary>
    public class CitizenAnimator : MonoBehaviour
    {
        private const float BobFrequency = 9f;
        private const float BobHeight = 0.06f;
        private const float BobLean = 4f;

        private readonly HashSet<int> _parameters = new HashSet<int>();
        private CitizenAISettings _settings;
        private Animator _animator;
        private Transform _model;
        private Vector3 _modelRestPosition;
        private Quaternion _modelRestRotation;
        private float _bobPhase;
        private int _speedHash;
        private int _movingHash;
        private int _carryingHash;
        private int _gatheredHash;

        public void Initialize(CitizenAISettings settings, Transform model)
        {
            _settings = settings;
            _model = model;
            _animator = GetComponentInChildren<Animator>();
            if (_animator != null)
            {
                // Com culling, o Animator para quando os renderers somem (dentro da barraca) e o rig volta à pose de bind.
                _animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            }

            if (_model != null)
            {
                _modelRestPosition = _model.localPosition;
                _modelRestRotation = _model.localRotation;
            }

            if (_animator != null && _animator.runtimeAnimatorController != null)
            {
                foreach (AnimatorControllerParameter parameter in _animator.parameters)
                {
                    _parameters.Add(parameter.nameHash);
                }
            }

            _speedHash = Hash(settings.SpeedParameter);
            _movingHash = Hash(settings.MovingParameter);
            _carryingHash = Hash(settings.CarryingParameter);
            _gatheredHash = Hash(settings.IdleGatherParameter);
        }

        public void SetMotion(float speed, bool carrying, bool gathered)
        {
            if (HasAnimator)
            {
                SetFloat(_speedHash, speed);
                SetBool(_movingHash, speed > 0.05f);
                SetBool(_carryingHash, carrying);
                SetBool(_gatheredHash, gathered);
                return;
            }

            ApplyProceduralBob(speed);
        }

        public void Trigger(string triggerName)
        {
            if (!HasAnimator || string.IsNullOrEmpty(triggerName))
            {
                return;
            }

            int hash = Animator.StringToHash(triggerName);
            if (_parameters.Contains(hash))
            {
                _animator.SetTrigger(hash);
            }
        }

        private bool HasAnimator => _animator != null && _animator.isActiveAndEnabled && _parameters.Count > 0;

        private static int Hash(string parameterName)
        {
            return string.IsNullOrEmpty(parameterName) ? 0 : Animator.StringToHash(parameterName);
        }

        private void SetFloat(int hash, float value)
        {
            if (hash != 0 && _parameters.Contains(hash))
            {
                _animator.SetFloat(hash, value);
            }
        }

        private void SetBool(int hash, bool value)
        {
            if (hash != 0 && _parameters.Contains(hash))
            {
                _animator.SetBool(hash, value);
            }
        }

        private void ApplyProceduralBob(float speed)
        {
            if (_model == null)
            {
                return;
            }

            if (speed <= 0.05f)
            {
                _bobPhase = 0f;
                _model.localPosition = Vector3.Lerp(_model.localPosition, _modelRestPosition, 10f * UnityEngine.Time.deltaTime);
                _model.localRotation = Quaternion.Slerp(_model.localRotation, _modelRestRotation, 10f * UnityEngine.Time.deltaTime);
                return;
            }

            _bobPhase += UnityEngine.Time.deltaTime * BobFrequency * Mathf.Clamp(speed / 2f, 0.6f, 1.6f);
            float bob = Mathf.Abs(Mathf.Sin(_bobPhase)) * BobHeight;
            float lean = Mathf.Sin(_bobPhase) * BobLean;
            _model.localPosition = _modelRestPosition + Vector3.up * bob;
            _model.localRotation = _modelRestRotation * Quaternion.Euler(0f, 0f, lean);
        }
    }
}
