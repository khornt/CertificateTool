namespace CertTool.Models;

public class AppConfig
{
    public string PorkbunApiKey { get; set; } = "pk1_f3e69d44d805f7c173487035685d2022cad8437e7281fa9483f469b2f5a1807c";

    public string PorkbunSecretApiKey { get; set; } =
        "sk1_d9d319a655530d23100530866ab4caf7a6077291387aa36514813dca9ef2a962";

    public List<string> RsaKeys { get; } = ["RS256", "RS384", "RS512"];
}