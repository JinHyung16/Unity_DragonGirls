using Game.Core;

namespace Game.DataLoader
{
    public partial class ElpisSwayStyleData
    {
        public ElpisSwayStyleWaveData Wave(int index)
        {
            return GameRoot.Instance.ElpisSwayStyleWaveDataContainer.Of(Id)[index];
        }
    }
}
