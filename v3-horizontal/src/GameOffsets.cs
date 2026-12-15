namespace Punkim
{
    // BUILD: Among Us 26576233 (Steam) / IL2CPP v31
    // GameAssembly.dll SHA-256:
    // 31042596E987D00A8A2F1E14A74EFF3F78ADC7852A0AB222D733340B833AA7F1
    //
    // Layout IL2CPP: MonoBehaviour 0x20 + InnerNetObject 0x18 = 0x38.
    // Os elos abaixo sao validados em runtime por back-pointer antes de qualquer uso:
    //   NetworkedPlayerInfo + 0x80 -> PlayerControl
    //   PlayerControl.CachedPlayerData (+0x78) == NetworkedPlayerInfo
    //   PlayerControl.NetTransform (+0xE0) -> CustomNetworkTransform
    //   CustomNetworkTransform.myPlayer (+0x38) == PlayerControl
    // Se qualquer elo falhar, ESP/radar ficam desligados e o motivo aparece no painel.
    internal static class GameOffsets
    {
        public const string ExpectedHash = "31042596E987D00A8A2F1E14A74EFF3F78ADC7852A0AB222D733340B833AA7F1";
        public const string BuildId = "26576233";
        public const string BuildLabel = "26576233 / IL2CPP v31";

        public const int RvaGameDataTypeInfo = 50142304;
        public const int RvaAmongUsClientTypeInfo = 50387624;
        public const int RvaMeetingHudTypeInfo = 50356040;

        public const int OffIl2CppClassStaticFields = 184;
        public const int OffIl2CppClassName = 16;
        public const int OffIl2CppClassImage = 0;

        // Secao .data do GameAssembly.dll (slots de TypeInfo inicializados em runtime)
        public const int RvaDataSection = 0x2EB1000;
        public const int SizeDataSection = 0x5C285C;
        public const long PreferredImageBaseLow = 0x180000000L;

        // GameData / lista
        public const int OffGameDataAllPlayers = 32;
        public const int OffListItems = 16;
        public const int OffListSize = 24;
        public const int OffArrayData = 32;
        public const int MaxPlayers = 64;

        // Singleton de rede
        public const int OffAmongUsClientGameState = 172;

        // NetworkedPlayerInfo (CONFIRMADO)
        public const int OffPlayerId = 56;
        public const int OffPlayerClientId = 60;
        public const int OffPlayerRoleType = 80;
        public const int OffPlayerOutfits = 88;
        public const int OffPlayerDisconnected = 100;
        public const int OffPlayerRole = 104;
        public const int OffRoleTeamType = 116;       // relativo ao RoleBehaviour
        public const int OffPlayerIsDead = 120;
        public const int OffPlayerWasEjected = 121;

        // NetworkedPlayerInfo.Object (DERIVADO)
        public const int OffPlayerObject = 128;       // 0x80

        // PlayerControl (DERIVADO)
        public const int OffPlayerControlPlayerId = 60;          // 0x3C
        public const int OffPlayerControlCachedPlayerData = 120; // 0x78
        public const int OffPlayerControlMyPhysics = 216;        // 0xD8
        public const int OffPlayerControlNetTransform = 224;     // 0xE0

        // PlayerPhysics (DERIVADO) - usado apenas como fallback para achar o jogador local
        public const int OffPlayerPhysicsInputHandler = 80;      // 0x50

        // CustomNetworkTransform (DERIVADO)
        public const int OffCustomNetworkTransformMyPlayer = 56;     // 0x38
        public const int OffCustomNetworkTransformLastPosition = 100; // 0x64, Vector2
        public const int OffCustomNetworkTransformLastPosSent = 108;  // 0x6C, Vector2

        // Outfits / dicionario (CONFIRMADO)
        public const int OffDictionaryEntries = 24;
        public const int OffDictionaryCount = 32;
        public const int OffDictEntryKey = 8;
        public const int OffDictEntryValue = 16;
        public const int DictionaryEntrySize = 24;
        public const int OffOutfitColorId = 16;
        public const int OffOutfitName = 64;

        // Strings IL2CPP (CONFIRMADO)
        public const int OffStringLength = 16;
        public const int OffStringChars = 20;
        public const int MaxStringChars = 64;

        // Ponteiros de usuario no x64
        public const ulong MinUserPointer = 0x100000000UL;
        public const ulong MaxUserPointer = 0x7FFFFFFFFFFFUL;

        // Projecao (camera ortografica do Among Us; ajustavel no painel)
        public const float DefaultOrthoSize = 3.0f;
        public const float DefaultEspScale = 1.0f;
    }
}
