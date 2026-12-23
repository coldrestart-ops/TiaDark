// Which signatures belong to which display scale, by the side of a small icon.
static partial class Signatures
{
    public static string[] For(int small)
    {
        switch (small)
        {
            case 16: return Data16;
            case 20: return Data;
            case 24: return Data24;
            case 28: return Data28;
            case 32: return Data32;
            default: return null;
        }
    }
}
