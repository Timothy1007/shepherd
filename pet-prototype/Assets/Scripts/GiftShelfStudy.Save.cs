namespace PetProto.ToyFactory
{
    // 只負責接線，規則在 ToyFactory/SideSave。說明見 docs/design/TOY_SIDE_SAVE.md。
    public sealed partial class GiftShelfStudy
    {
        public SideVitals Vitals { get; private set; }

        /// <summary>敵人或危險機械碰到粉寶時呼叫。真的扣到一格才回傳 true。</summary>
        public bool Hurt() => Vitals && Vitals.Hurt();

        partial void SaveReady()
        {
            Vitals = gameObject.AddComponent<SideVitals>();
            Vitals.Begin(new SideProgress(SideProgress.DefaultPath), RestoreProgress, () => fade > 0f);
        }

        partial void ProgressChanged(string key)
        {
            if (Vitals) Vitals.Record(key);
        }
    }
}