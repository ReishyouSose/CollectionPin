namespace CollectionPin.Scripts.Validata
{
    public class AntMerchantAlive : DataValidAction
    {
        public override void Init(string[] args)
        {

        }
        public override bool IsMet()
        {
            var pd = PlayerData.instance;
            return pd.scenesMapped.Contains("Ant_Merchant_left") || pd.SeenAntMerchantDead;
        }
    }
}
