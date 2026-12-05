using System;
using Game.Core;
using Game.DataLoader;
using Game.System;
using Game.UIFramework;
using Game.Utility;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Game.UI
{
    public class HeadquartersBuildingComponent : BaseComponent
    {
        [SerializeField] private CButton _button;
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _name;
        [SerializeField] private CostLabelComponent _collect;
        [SerializeField] private TextMeshProUGUI _timer;
        [SerializeField] private TextMeshProUGUI _producing;
        [SerializeField] private GameObject _timerRoot;
        [SerializeField] private GameObject _lock;
        [SerializeField] private RedDotComponent _redDot;
        [SerializeField] private UIEnableController _bubble;
        [SerializeField] private Image _bubbleIcon;

        private HeadquartersProductionData _row;

        public HeadquartersProductionData Row => _row;

        private TweenHandle _rotate;

        public event Action<HeadquartersProductionData> OnClicked;

        protected override void Awake()
        {
            base.Awake();
            _button.onClick.AddListener(() => OnClicked?.Invoke(_row));
        }

        public void SetData(HeadquartersProductionData row)
        {
            _row = row;
            _icon.sprite = SpriteLoaders.Instance.Get(row.IconPath);
            _bubbleIcon.sprite = CurrencyHelper.GetIcon(row.CurrencyType);
            _name.SetText(row.Name);
            Refresh();
        }

        public void Refresh()
        {
            var production = GameManager.Instance.ProductionMgr;
            var unlocked = production.IsUnlocked(_row);
            var ready = unlocked && production.IsReady(_row);
            _lock.SetActive(unlocked == false);
            _redDot.SetVisible(ready);
            _bubble.Set(ready ? "Ready" : "None");
            _collect.gameObject.SetActive(ready);
            if (ready)
            {
                _collect.Set(CostText.Cost(LocalKey.Headquarters_Collect, _row.CurrencyType, Format.Compact(EconomyManager.ScaleGold(_row.CurrencyType, _row.ProductionAmount))));
            }
            var producing = unlocked && ready == false;
            _timerRoot.SetActive(producing);
            if (producing)
            {
                _timer.SetText(UIFormat.Clock(production.Remaining(_row)));
                StartRotate();
            }
            else
            {
                StopRotate();
            }
        }

        public void Stop()
        {
            StopRotate();
        }

        private void StartRotate()
        {
            if (_rotate != null)
            {
                return;
            }
            _rotate = Tween.Loop(Rotate).SetLink(this);
        }

        private void StopRotate()
        {
            _rotate?.Kill();
            _rotate = null;
            _timer.alpha = 1f;
            _producing.alpha = 0f;
        }

        private void Rotate(float elapsed)
        {
            var headquartersTimerStyleData = GameRoot.Instance.HeadquartersTimerStyleDataContainer.Data;
            var fade = headquartersTimerStyleData.FadeSeconds;
            var half = headquartersTimerStyleData.TimerSeconds + fade * 2f;
            var t = elapsed % (half + headquartersTimerStyleData.LabelSeconds + fade * 2f);
            var showLabel = t >= half;
            var local = showLabel ? t - half : t;
            var hold = showLabel ? headquartersTimerStyleData.LabelSeconds : headquartersTimerStyleData.TimerSeconds;
            var alpha = local < fade ? local / fade
                : local < fade + hold ? 1f
                : 1f - (local - fade - hold) / fade;
            _timer.alpha = showLabel ? 0f : alpha;
            _producing.alpha = showLabel ? alpha : 0f;
        }
    }
}
