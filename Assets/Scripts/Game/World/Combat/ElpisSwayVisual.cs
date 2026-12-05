using Game.Core;
using Game.DataLoader;
using UnityEngine;

namespace Game.World
{
    public class ElpisSwayVisual : CharacterSwayVisual
    {
        [SerializeField] private int _elpisId;

        private float _bank;

        private float _previousBank;

        private bool _bankStarted;

        private float _turn;

        private float[][] _leanArray;

        private float[][] _leanVelocityArray;

        public void SetBank(float bank)
        {
            _bank = bank;
        }

        protected override void Prepare(float time, float dt)
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            if (_leanArray == null)
            {
                _leanArray = new float[ChainCount][];
                _leanVelocityArray = new float[ChainCount][];
                for(int i = 0; i < ChainCount; ++i)
                {
                    _leanArray[i] = new float[BoneCount(i)];
                    _leanVelocityArray[i] = new float[BoneCount(i)];
                }
            }
            UpdateTurn(dt);
            for(int c = 0; c < _leanArray.Length; ++c)
            {
                var lean = _leanArray[c];
                var velocity = _leanVelocityArray[c];
                var stiffness = elpisSwayStyleData.BankStiffness;
                for(int i = 0; i < lean.Length; ++i)
                {
                    var pull = stiffness * stiffness * (_bank - lean[i]) - 2f * elpisSwayStyleData.BankDampingRatio * stiffness * velocity[i];
                    velocity[i] += pull * dt;
                    lean[i] += velocity[i] * dt;
                    stiffness *= elpisSwayStyleData.BankStiffnessPerBone;
                }
            }
        }

        protected override float Speed()
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            return (1f + elpisSwayStyleData.BankSpeedUp * Mathf.Abs(_bank)) * (1f - (1f - elpisSwayStyleData.TurnSpeed) * _turn);
        }

        protected override float Sway()
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            return (1f - elpisSwayStyleData.BankSwayDamp * Mathf.Abs(_bank)) * elpisSwayStyleData.FlapScale;
        }

        protected override float ChainAmplitude(int chain)
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            return 1f + (elpisSwayStyleData.Wave(chain).TurnAmplitude - 1f) * _turn;
        }

        protected override float BoneDegrees(int chain, int bone)
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            var wave = elpisSwayStyleData.Wave(chain);
            return (wave.BankDegrees + wave.BankDegreesPerBone * bone) * _leanArray[chain][bone];
        }

        protected override float Width(int chain, float pivotWidth)
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            return pivotWidth + elpisSwayStyleData.Wave(chain).BankScale * _leanArray[chain][0];
        }

        private void UpdateTurn(float dt)
        {
            var elpisSwayStyleData = GameRoot.Instance.ElpisSwayStyleDataContainer.Of(_elpisId);
            if (_bankStarted == false)
            {
                _bankStarted = true;
                _previousBank = _bank;
            }
            if (dt <= 0f)
            {
                return;
            }
            var rate = Mathf.Abs(_bank - _previousBank) / dt;
            _previousBank = _bank;
            var target = elpisSwayStyleData.TurnRateFull > 0f ? Mathf.Clamp01(rate / elpisSwayStyleData.TurnRateFull) : 0f;
            var release = elpisSwayStyleData.TurnHoldSeconds > 0f ? dt / elpisSwayStyleData.TurnHoldSeconds : 1f;
            _turn = Mathf.Max(target, _turn - release);
        }
    }
}
