using System.Collections.Generic;

namespace Game.DataLoader
{
    public class ElpisSwayStyleDataContainer : ElpisSwayStyleDataDictionaryContainer
    {
        private Dictionary<int, ElpisSwayStyleData> _elpisIdDict;

        public override void Clear()
        {
            _elpisIdDict?.Clear();
            base.Clear();
        }

        protected override void SubCollectionConstructor(int count)
        {
            base.SubCollectionConstructor(count);
            _elpisIdDict = new Dictionary<int, ElpisSwayStyleData>(count);
        }

        protected override void SubCollectionAdd(int key, ElpisSwayStyleData value)
        {
            base.SubCollectionAdd(key, value);
            _elpisIdDict[value.ElpisId] = value;
        }

        public ElpisSwayStyleData Of(int elpisId)
        {
            _elpisIdDict.TryGetValue(elpisId, out var value);
            return value;
        }
    }
}
