using System.Xml;
using HearthDb.Enums;

namespace HsbgKifu.Cards;

/// <summary>1 枚のカードの情報（プラグインが HearthDb の Card から読んでいたもの）。</summary>
public sealed record CardInfo(string CardId, int DbfId, string? Name, int TechLevel, Race Race, Race SecondaryRace, int Attack, int Health)
{
    /// <summary>CARDTYPE（ミニオン = 4、エンチャント = 6）。</summary>
    public CardType Type { get; init; }
    /// <summary>種族（1 つ目と 2 つ目以降。HearthstoneJSON の races と同じ集合）。</summary>
    public IReadOnlyList<Race> Races { get; init; } = Array.Empty<Race>();
    /// <summary>BACON_TRIPLED_BASE_MINION_ID（金色 → 基本のミニオンの DBF ID。無ければ 0）。</summary>
    public int NormalDbfId { get; init; }
}

/// <summary>
/// カードの情報。HDT が hearthstonejson から更新し続ける <c>%APPDATA%\HearthstoneDeckTracker\CardDefs\CardDefs.base.xml</c> を読む（HDT を使い続ける前提。docs/research.md §4）。
/// 名前は英語（enUS。プラグインの記録と同じ）。2 つ目の種族は HearthDb の Card.SecondaryRace と同じく、
/// 種族のタグ（RaceUtils.TagRaceMap）のうち最初に出てくる、1 つ目の種族と違うもの。
/// ファイルが無ければ空（名前などは null になる）。
/// </summary>
public sealed class CardDb
{
    private const int CardNameTag = (int)GameTag.CARDNAME;
    private readonly Dictionary<string, CardInfo> _byCardId = new(StringComparer.Ordinal);
    private readonly Dictionary<int, CardInfo> _byDbfId = new();
    private readonly Dictionary<string, string> _normalByCardId = new(StringComparer.Ordinal);

    public static readonly CardDb Empty = new();

    private CardDb() { }

    public int Count => _byCardId.Count;

    /// <summary>CardDefs.base.xml の作られたビルド（ルートの build 属性）。</summary>
    public int? Build { get; private set; }

    public static string DefaultPath =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "HearthstoneDeckTracker", "CardDefs", "CardDefs.base.xml");

    public CardInfo? ByCardId(string? cardId) => cardId != null && _byCardId.TryGetValue(cardId, out var c) ? c : null;

    public CardInfo? ByDbfId(int? dbfId) => dbfId is { } d && _byDbfId.TryGetValue(d, out var c) ? c : null;

    public bool HasCard(string? cardId) => cardId != null && _byCardId.ContainsKey(cardId);

    /// <summary>DBF ID → CardID。無ければ null。</summary>
    public string? CardIdOfDbf(int dbfId) => _byDbfId.TryGetValue(dbfId, out var c) ? c.CardId : null;

    public int DbfIdOfCard(string? cardId) => cardId != null && _byCardId.TryGetValue(cardId, out var c) ? c.DbfId : 0;

    /// <summary>金色カードの基本カード ID（無ければ null）。</summary>
    public string? NormalIdOf(string? cardId) => cardId != null && _normalByCardId.TryGetValue(cardId, out var n) ? n : null;

    public bool HasNormalId(string? cardId) => cardId != null && _normalByCardId.ContainsKey(cardId);

    /// <summary>種族に MECHANICAL か ALL を含むか（BG の「機械」判定）。</summary>
    public bool IsMechanicalOrAll(string? cardId)
    {
        var c = ByCardId(cardId);
        if (c == null) return false;
        foreach (var r in c.Races)
            if (r == Race.MECHANICAL || r == Race.ALL) return true;
        return false;
    }

    /// <summary>
    /// CardID の正規化（Python 参照実装の CardDB.canonical）。カード DB に無い・ティア 0 の ID には BG_ を付け、
    /// 金色なら基本カードに戻す。BG_ を付けても見つからない Minion 派生クラスの CardID はそのまま使う。
    /// </summary>
    public string CanonicalCardId(string? text)
    {
        if (text == null) text = "Unknown";
        var c = ByCardId(text);
        var fixedId = c == null || c.TechLevel == 0 ? "BG_" + text : text;
        if (_byCardId.ContainsKey(fixedId))
            return _normalByCardId.TryGetValue(fixedId, out var n) ? n : fixedId;
        if (HiddenCardData.MinionCtorIds.Contains(text))
            return _normalByCardId.TryGetValue(text, out var n2) ? n2 : text;
        return fixedId;
    }

    public static CardDb Load(string? path = null)
    {
        path ??= DefaultPath;
        if (!File.Exists(path)) return Empty;
        var db = new CardDb();
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, 1 << 16);
        using var reader = XmlReader.Create(stream, new XmlReaderSettings { IgnoreComments = true, IgnoreWhitespace = true, DtdProcessing = DtdProcessing.Ignore });
        while (reader.Read())
        {
            if (reader.NodeType != XmlNodeType.Element) continue;
            if (reader.Name == "CardDefs" && int.TryParse(reader.GetAttribute("build"), out var build)) db.Build = build;
            else if (reader.Name == "Entity") db.ReadEntity(reader);
        }
        db.BuildNormalMap();
        return db;
    }

    private void ReadEntity(XmlReader reader)
    {
        var cardId = reader.GetAttribute("CardID");
        _ = int.TryParse(reader.GetAttribute("ID"), out var dbfId);
        if (string.IsNullOrEmpty(cardId) || reader.IsEmptyElement) return;
        string? name = null;
        int techLevel = 0, race = 0, attack = 0, health = 0, normalDbf = 0;
        CardType type = default;
        var raceTags = new List<Race>();
        var depth = reader.Depth;
        while (reader.Read() && !(reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth))
        {
            if (reader.NodeType != XmlNodeType.Element || reader.Name != "Tag" || reader.Depth != depth + 1) continue;
            if (!int.TryParse(reader.GetAttribute("enumID"), out var tag)) continue;
            if (RaceUtils.TagRaceMap.TryGetValue(tag, out var r)) raceTags.Add(r);
            if (tag == CardNameTag)
            {
                name = ReadEnUs(reader);
                continue;
            }
            _ = int.TryParse(reader.GetAttribute("value"), out var value);
            switch ((GameTag)tag)
            {
                case GameTag.TECH_LEVEL: techLevel = value; break;
                case GameTag.CARDRACE: race = value; break;
                case GameTag.ATK: attack = value; break;
                case GameTag.HEALTH: health = value; break;
                case GameTag.CARDTYPE: type = (CardType)value; break;
                case GameTag.BACON_TRIPLED_BASE_MINION_ID: normalDbf = value; break;
            }
        }
        var primary = (Race)race;
        var secondary = raceTags.FirstOrDefault(x => x != primary, Race.INVALID);
        var races = new List<Race>();
        if (primary != Race.INVALID) races.Add(primary);
        foreach (var r in raceTags)
            if (r != Race.INVALID && !races.Contains(r)) races.Add(r);
        var info = new CardInfo(cardId, dbfId, name, techLevel, primary, secondary, attack, health)
        {
            Type = type,
            Races = races,
            NormalDbfId = normalDbf,
        };
        _byCardId[cardId] = info;
        if (dbfId > 0) _byDbfId[dbfId] = info;
    }

    private void BuildNormalMap()
    {
        foreach (var (cardId, info) in _byCardId)
        {
            if (info.NormalDbfId > 0 && _byDbfId.TryGetValue(info.NormalDbfId, out var normal))
                _normalByCardId[cardId] = normal.CardId;
        }
    }

    /// <summary>LocString の Tag の中の &lt;enUS&gt;。</summary>
    private static string? ReadEnUs(XmlReader reader)
    {
        if (reader.IsEmptyElement) return null;
        var depth = reader.Depth;
        string? value = null;
        reader.Read();
        // ReadElementContentAsString は読み終えた要素の次へ進むので、Read と混ぜて </Tag> を読み飛ばさないようにする（</Tag> の上で止まる）
        while (!reader.EOF && !(reader.NodeType == XmlNodeType.EndElement && reader.Depth == depth))
        {
            if (reader.NodeType == XmlNodeType.Element && reader.Name == "enUS") value = reader.ReadElementContentAsString();
            else reader.Read();
        }
        return value;
    }
}
