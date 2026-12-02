namespace Deepbound.World
{
    public partial class Breakable
    {
        public bool Lit => broken;

        public void ServerIgnite()
        {
            if (IsServer && Type.Value == Kind.PowderBarrel) ServerBreak();
        }
    }
}
