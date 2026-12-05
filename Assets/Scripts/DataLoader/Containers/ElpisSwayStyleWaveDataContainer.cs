using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisSwayStyleWaveDataContainer : ElpisSwayStyleWaveDataDictionaryContainer
    {
        private static readonly IReadOnlyList<ElpisSwayStyleWaveData> EmptyList = new ElpisSwayStyleWaveData[0];

        private Dictionary<int, List<ElpisSwayStyleWaveData>> _elpisSwayStyleIdDict;

        public override void Clear()
        {
            _elpisSwayStyleIdDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _elpisSwayStyleIdDict = new Dictionary<int, List<ElpisSwayStyleWaveData>>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisSwayStyleWaveData value)
        {
            base.SubCollectionAdd(key, value);
            if (_elpisSwayStyleIdDict.TryGetValue(value.ElpisSwayStyleId, out var list) == false)
            {
                list = new List<ElpisSwayStyleWaveData>(4);
                _elpisSwayStyleIdDict.Add(value.ElpisSwayStyleId, list);
            }
            var at = list.Count;
            while (at > 0 && list[at - 1].Order > value.Order)
            {
                --at;
            }
            list.Insert(at, value);
        }

        public IReadOnlyList<ElpisSwayStyleWaveData> Of(int elpisSwayStyleId)
        {
            return _elpisSwayStyleIdDict.TryGetValue(elpisSwayStyleId, out var list) ? list : EmptyList;
        }
    }
}
