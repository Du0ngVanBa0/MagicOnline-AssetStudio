using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public class HeroSkillInfo
    {
        public int Id;
        public string Name;
        public string Description;
        public int Star;
        public int BaseValue;
        public int GrowValue;
        public int Chance;       // per-1000 (e.g. 300 = 30%)
        public int Scope;
        public int Party;     // 1=Allies, 2=Enemies
        public int SkillType; // 1=Attack, 2=Heal, 3=Buff, 4=Control
        public int StatusId;
        public string StatusName;
        public string StatusEffect;
        public int StatusRound;
        public int StatusChance; // per-1000 (e.g. 500 = 50%)
        public int SpCost;
    }

    public class HeroAwakenInfo
    {
        public int SlotIndex;    // 1..10
        public int RawLevel;     // e.g. 51 = 5*+1, 70 = 7*, 81 = 8*+1
        public int UnlockStar;   // RawLevel / 10
        public int UnlockPlus;   // RawLevel % 10
        public int SkillId;
        public string Name;
        public string Description;
        public int SkillType;    // 1=Battle/Active, 2=Passive, 3=Team Aura
        public int EffectValue;

        public string UnlockLabel
        {
            get
            {
                if (RawLevel <= 0) return "-";
                if (UnlockPlus > 0) return string.Format("{0}★ +{1}", UnlockStar, UnlockPlus);
                return string.Format("{0}★", UnlockStar);
            }
        }

        public string TypeLabel
        {
            get
            {
                if (SkillType == 3) return L10n.T("Hào quang đội", "Team Aura");
                if (SkillType == 1) return L10n.T("Hiệu ứng chiến đấu", "Battle Trigger");
                return L10n.T("Nội tại chỉ số", "Passive Stat");
            }
        }
    }

    public class HeroRelationInfo
    {
        public int RelationId;
        public string Name;
        public int Type; // 1 = Hero Partners, 2 = Equipment
        public List<string> PartnerNames = new List<string>();
        public string EquipName;
        public int EquipStar;
        public int HpPermille;
        public int AttPermille;
        public int DefPermille;
        public int MpPermille;

        public string RequirementSummary
        {
            get
            {
                if (Type == 2)
                {
                    if (string.IsNullOrEmpty(EquipName)) return L10n.T("Trang bị", "Equipment");
                    return EquipStar > 0
                        ? string.Format("{0} ({1}★)", EquipName, EquipStar)
                        : EquipName;
                }
                if (PartnerNames.Count == 0) return "-";
                return string.Join(" + ", PartnerNames.ToArray());
            }
        }

        public string BonusSummary
        {
            get
            {
                List<string> parts = new List<string>();
                if (HpPermille > 0) parts.Add("HP +" + FormatPct(HpPermille));
                if (AttPermille > 0) parts.Add("ATK +" + FormatPct(AttPermille));
                if (DefPermille > 0) parts.Add("DEF +" + FormatPct(DefPermille));
                if (MpPermille > 0) parts.Add("Magic +" + FormatPct(MpPermille));
                return parts.Count > 0 ? string.Join(", ", parts.ToArray()) : "-";
            }
        }

        private static string FormatPct(int permille)
        {
            if (permille % 10 == 0) return (permille / 10) + "%";
            return (permille / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }
    }

    public class HeroFullInfo
    {
        public int CharId;
        public int RoleId;
        public string Name;
        public int Star;
        public string Quality;
        public int Career; // 1=Attack, 2=Magic, 3=Defense, 4=Power
        public string Race;
        public int BottomStar;
        public int TopStar;
        public string Source;
        public string Description;
        public string BodyFile;

        public int HpBase, HpGrow;
        public int AttBase, AttGrow;
        public int DefBase, DefGrow;
        public int MpBase, MpGrow;

        public int Critical, Dodge, Blocking, Hit, Toughness, Parry, Sp;

        public HeroSkillInfo NormalSkill;
        public HeroSkillInfo TalentSkill;
        public HeroSkillInfo UltimateSkill;

        public List<HeroAwakenInfo> Awakens = new List<HeroAwakenInfo>();
        public List<HeroRelationInfo> Relations = new List<HeroRelationInfo>();

        public string CareerLabel
        {
            get
            {
                switch (Career)
                {
                    case 1: return L10n.T("Attack (Công kích)", "Attack");
                    case 2: return L10n.T("Magic (Phép thuật)", "Magic");
                    case 3: return L10n.T("Defense (Phòng thủ)", "Defense");
                    case 4: return L10n.T("Power (Toàn năng)", "Power");
                    default: return L10n.T("Khác", "Other");
                }
            }
        }

        public string FormatPlainText(int evolvePlus = 0)
        {
            StringBuilder sb = new StringBuilder();
            string plusTag = evolvePlus > 0 ? (" +" + evolvePlus) : "";
            sb.AppendFormat("{0} ({1}★{2} | {3} | {4})", Name, Star, plusTag, string.IsNullOrEmpty(Quality) ? "-" : Quality, CareerLabel);
            sb.AppendLine();
            sb.AppendFormat("ID: {0} | RoleID: {1} | {2}: {3}★-{4}★",
                CharId, RoleId, L10n.T("Phẩm sao", "Star Range"), BottomStar, TopStar);
            if (!string.IsNullOrEmpty(Race)) sb.AppendFormat(" | {0}: {1}", L10n.T("Tộc", "Race"), Race);
            sb.AppendLine();
            if (!string.IsNullOrEmpty(Description) && !Description.Equals(Name, StringComparison.OrdinalIgnoreCase))
            {
                sb.AppendLine(Description);
            }

            sb.AppendLine();
            sb.AppendLine(L10n.T("=== CHỈ SỐ CƠ BẢN (TĂNG TRƯỞNG) ===", "=== BASE STATS (GROWTH) ==="));
            sb.AppendFormat("HP: {0:N0} (+{1}) | ATK: {2:N0} (+{3}) | DEF: {4:N0} (+{5}) | Magic: {6:N0} (+{7})",
                HpBase, HeroInfoDatabase.FormatGrowPerLv(HpGrow, evolvePlus),
                AttBase, HeroInfoDatabase.FormatGrowPerLv(AttGrow, evolvePlus),
                DefBase, HeroInfoDatabase.FormatGrowPerLv(DefGrow, evolvePlus),
                MpBase, HeroInfoDatabase.FormatGrowPerLv(MpGrow, evolvePlus));
            sb.AppendLine();

            List<string> sec = new List<string>();
            if (Critical > 0) sec.Add("Crit " + (Critical / 10.0).ToString("0.#") + "%");
            if (Dodge > 0) sec.Add("Dodge " + (Dodge / 10.0).ToString("0.#") + "%");
            if (Hit > 0) sec.Add("Hit " + (Hit / 10.0).ToString("0.#") + "%");
            if (Blocking > 0) sec.Add("Block " + (Blocking / 10.0).ToString("0.#") + "%");
            if (Toughness > 0) sec.Add("Tough " + (Toughness / 10.0).ToString("0.#") + "%");
            if (Parry > 0) sec.Add("Parry " + (Parry / 10.0).ToString("0.#") + "%");
            if (sec.Count > 0) sb.AppendLine(string.Join(" | ", sec.ToArray()));

            sb.AppendLine();
            sb.AppendLine(L10n.T("=== KỸ NĂNG (SKILLS) ===", "=== SKILLS ==="));
            if (UltimateSkill != null)
            {
                List<string> uTags = new List<string>();
                if (Sp > 0) uTags.Add("SP " + Sp);
                if (UltimateSkill.BaseValue > 0 && UltimateSkill.SkillType != 3)
                {
                    string pfx = (UltimateSkill.SkillType == 2) ? "Heal " : "DMG ";
                    uTags.Add(string.Format("{0}{1}%", pfx, UltimateSkill.BaseValue));
                }
                if (!string.IsNullOrEmpty(UltimateSkill.StatusEffect) && UltimateSkill.StatusChance > 0)
                {
                    uTags.Add(HeroInfoDatabase.FormatStatusTag(UltimateSkill.StatusEffect, UltimateSkill.StatusChance, UltimateSkill.StatusRound));
                }
                sb.AppendFormat("[Ultimate] {0}{1}",
                    UltimateSkill.Name, uTags.Count > 0 ? " (" + string.Join(" | ", uTags.ToArray()) + ")" : "");
                sb.AppendLine();
                sb.AppendLine("  " + UltimateSkill.Description);
            }
            if (TalentSkill != null)
            {
                List<string> tTags = new List<string>();
                if (TalentSkill.Chance > 0) tTags.Add((TalentSkill.Chance / 10.0).ToString("0.#") + "%");
                if (TalentSkill.BaseValue > 0)
                {
                    tTags.Add(string.Format("DMG {0}%", TalentSkill.BaseValue));
                }
                sb.AppendFormat("[Talent / Nội tại] {0}{1}",
                    TalentSkill.Name, tTags.Count > 0 ? " (" + string.Join(" | ", tTags.ToArray()) + ")" : "");
                sb.AppendLine();
                sb.AppendLine("  " + TalentSkill.Description);
            }
            if (NormalSkill != null)
            {
                sb.AppendFormat("[Normal] {0}: {1}", NormalSkill.Name, NormalSkill.Description);
                sb.AppendLine();
            }

            if (Awakens.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(L10n.T("=== THỨC TỈNH / NỘI TẠI (AWAKEN) ===", "=== AWAKEN SKILLS ==="));
                for (int i = 0; i < Awakens.Count; i++)
                {
                    HeroAwakenInfo a = Awakens[i];
                    sb.AppendFormat("  [{0}] {1} — {2}", a.UnlockLabel, a.Name, a.Description);
                    sb.AppendLine();
                }
            }

            if (Relations.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine(L10n.T("=== KÍCH DUYÊN (FATE / BONDS) ===", "=== FATE BONDS ==="));
                for (int i = 0; i < Relations.Count; i++)
                {
                    HeroRelationInfo r = Relations[i];
                    sb.AppendFormat("  • {0}: {1}  =>  {2}", r.Name, r.RequirementSummary, r.BonusSummary);
                    sb.AppendLine();
                }
            }

            return sb.ToString().Trim();
        }
    }

    public class HeroInfoDatabase
    {
        private const string HashCharacter = "57f93f1f14559cd6d2d3af6637f68920";
        private const string HashRole = "a91459e1d0251542b2d0453bdce098ce";
        private const string HashUltimate = "c4f0d3d59288ed866274f22f16067bcc";
        private const string HashTalent = "2c4bfc3f9ef78ecc17d97556c0e7ee7f";
        private const string HashAwaken = "dfbf16e8d4f739828ec951325226ddbd";
        private const string HashRelation = "1b3f5585f152fb727854937366f4ed6f";
        private const string HashEquipment = "d75f3e5e90ac42027d9d6fb2f0c2a018";
        private const string HashStatus = "5f8c74c8e06c70bcdc8eb244bb5329e2";

        public bool IsLoaded { get; private set; }
        public string LoadError { get; private set; }
        private readonly Dictionary<int, HeroFullInfo> _byCharId = new Dictionary<int, HeroFullInfo>();
        private readonly Dictionary<string, HeroFullInfo> _byBodyFile = new Dictionary<string, HeroFullInfo>(StringComparer.OrdinalIgnoreCase);

        public HeroFullInfo GetHero(int charId, string bodyFile)
        {
            HeroFullInfo info;
            if (charId > 0 && _byCharId.TryGetValue(charId, out info)) return info;
            if (!string.IsNullOrEmpty(bodyFile) && _byBodyFile.TryGetValue(bodyFile.Trim(), out info)) return info;
            return null;
        }

        public int Count { get { return _byCharId.Count; } }

        public void LoadFromAssets(string assetsDir)
        {
            IsLoaded = false;
            LoadError = null;
            _byCharId.Clear();
            _byBodyFile.Clear();

            try
            {
                string txtChar = ReadDecrypted(assetsDir, HashCharacter);
                string txtRole = ReadDecrypted(assetsDir, HashRole);
                if (string.IsNullOrEmpty(txtChar) || string.IsNullOrEmpty(txtRole))
                {
                    LoadError = "Không tìm thấy XmlCharacter / XmlRole trong apk_decompiled\\assets.";
                    return;
                }

                Dictionary<int, Dictionary<string, string>> chars = ParseLuaIdTables(txtChar);
                Dictionary<int, Dictionary<string, string>> roles = ParseLuaIdTables(txtRole);
                Dictionary<int, Dictionary<string, string>> ults = ParseLuaIdTables(ReadDecrypted(assetsDir, HashUltimate));
                Dictionary<int, Dictionary<string, string>> tals = ParseLuaIdTables(ReadDecrypted(assetsDir, HashTalent));
                Dictionary<int, Dictionary<string, string>> awks = ParseLuaIdTables(ReadDecrypted(assetsDir, HashAwaken));
                Dictionary<int, Dictionary<string, string>> rels = ParseLuaIdTables(ReadDecrypted(assetsDir, HashRelation));
                Dictionary<int, Dictionary<string, string>> equips = ParseLuaIdTables(ReadDecrypted(assetsDir, HashEquipment));
                Dictionary<int, Dictionary<string, string>> stats = ParseLuaIdTables(ReadDecrypted(assetsDir, HashStatus));

                // Map roleId -> display name
                Dictionary<int, string> roleNames = new Dictionary<int, string>();
                foreach (KeyValuePair<int, Dictionary<string, string>> kv in roles)
                {
                    string n = GetStr(kv.Value, "name");
                    if (string.IsNullOrEmpty(n) || n == "0") n = GetStr(kv.Value, "nickname");
                    if (!string.IsNullOrEmpty(n)) roleNames[kv.Key] = n.Trim();
                }

                foreach (KeyValuePair<int, Dictionary<string, string>> kv in chars)
                {
                    int charId = kv.Key;
                    Dictionary<string, string> c = kv.Value;
                    int roleId = GetInt(c, "roleId");
                    Dictionary<string, string> r = null;
                    roles.TryGetValue(roleId, out r);

                    HeroFullInfo h = new HeroFullInfo
                    {
                        CharId = charId,
                        RoleId = roleId,
                        Name = CleanName(GetStr(c, "nickname"), r != null ? GetStr(r, "name") : ""),
                        Star = GetInt(c, "star"),
                        Quality = r != null ? GetStr(r, "quality") : "",
                        Career = r != null ? GetInt(r, "career") : 0,
                        Race = r != null ? GetStr(r, "race") : "",
                        BottomStar = r != null ? GetInt(r, "bottomStar") : GetInt(c, "star"),
                        TopStar = r != null ? GetInt(r, "topStar") : GetInt(c, "star"),
                        Source = CleanStr(GetStr(c, "source")),
                        Description = r != null ? CleanStr(GetStr(r, "description")) : "",
                        BodyFile = CleanStr(GetStr(c, "body")),
                        HpBase = GetInt(c, "hpBase"),
                        HpGrow = GetInt(c, "hpGrow"),
                        AttBase = GetInt(c, "attBase"),
                        AttGrow = GetInt(c, "attGrow"),
                        DefBase = GetInt(c, "defBase"),
                        DefGrow = GetInt(c, "defGrow"),
                        MpBase = GetInt(c, "mpBase"),
                        MpGrow = GetInt(c, "mpGrow"),
                        Critical = GetInt(c, "critical"),
                        Dodge = GetInt(c, "dodge"),
                        Blocking = GetInt(c, "blocking"),
                        Hit = GetInt(c, "hit"),
                        Toughness = GetInt(c, "toughness"),
                        Parry = GetInt(c, "parry"),
                        Sp = GetInt(c, "sp")
                    };

                    // Normal Skill
                    if (r != null)
                    {
                        int normId = GetInt(r, "normalSkill");
                        h.NormalSkill = BuildTalentSkill(normId, tals);
                    }

                    // Talent Skill (Innate trigger)
                    int talId = GetInt(c, "talentSkill");
                    h.TalentSkill = BuildTalentSkill(talId, tals);

                    // Ultimate Skill
                    int ultId = GetInt(c, "ultimateSkill");
                    h.UltimateSkill = BuildUltimateSkill(ultId, h.Sp, ults, stats);

                    // Awaken Skills (1..10)
                    if (r != null)
                    {
                        for (int idx = 1; idx <= 10; idx++)
                        {
                            int aId = GetInt(r, "awakenSkill" + idx);
                            int aLv = GetInt(r, "awakenLevel" + idx);
                            if (aId <= 0) continue;
                            Dictionary<string, string> aw;
                            if (!awks.TryGetValue(aId, out aw)) continue;

                            HeroAwakenInfo ai = new HeroAwakenInfo
                            {
                                SlotIndex = idx,
                                RawLevel = aLv,
                                UnlockStar = aLv / 10,
                                UnlockPlus = aLv % 10,
                                SkillId = aId,
                                Name = CleanStr(GetStr(aw, "name")),
                                Description = CleanStr(GetStr(aw, "description")),
                                SkillType = GetInt(aw, "type"),
                                EffectValue = GetInt(aw, "effectValue")
                            };
                            h.Awakens.Add(ai);
                        }

                        // Relations / Fate Bonds (1..6)
                        for (int idx = 1; idx <= 6; idx++)
                        {
                            int relId = GetInt(r, "relationId" + idx);
                            if (relId <= 0) continue;
                            Dictionary<string, string> rd;
                            if (!rels.TryGetValue(relId, out rd)) continue;

                            HeroRelationInfo ri = new HeroRelationInfo
                            {
                                RelationId = relId,
                                Name = CleanStr(GetStr(rd, "name")),
                                Type = GetInt(rd, "type"),
                                HpPermille = GetInt(rd, "hp"),
                                AttPermille = GetInt(rd, "att"),
                                DefPermille = GetInt(rd, "def"),
                                MpPermille = GetInt(rd, "mp")
                            };

                            if (ri.Type == 2)
                            {
                                int eqId = GetInt(rd, "equip");
                                Dictionary<string, string> eq;
                                if (eqId > 0 && equips.TryGetValue(eqId, out eq))
                                {
                                    ri.EquipName = CleanStr(GetStr(eq, "name"));
                                    ri.EquipStar = GetInt(eq, "star");
                                }
                                else if (eqId > 0)
                                {
                                    ri.EquipName = "Equip #" + eqId;
                                }
                            }
                            else
                            {
                                List<string> seenLow = new List<string>();
                                for (int k = 1; k <= 5; k++)
                                {
                                    int pRole = GetInt(rd, "roleId" + k);
                                    if (pRole <= 0) continue;
                                    string pn;
                                    if (!roleNames.TryGetValue(pRole, out pn)) pn = "Hero #" + pRole;
                                    ri.PartnerNames.Add(pn);
                                    seenLow.Add(pn.ToLowerInvariant());
                                }
                                string rawPNames = CleanStr(GetStr(rd, "partnerNames"));
                                if (!string.IsNullOrEmpty(rawPNames))
                                {
                                    string[] toks = rawPNames.Split(',');
                                    for (int ti = 0; ti < toks.Length; ti++)
                                    {
                                        string pn = toks[ti].Trim();
                                        if (string.IsNullOrEmpty(pn)) continue;
                                        string pl = pn.ToLowerInvariant();
                                        bool dup = false;
                                        for (int si = 0; si < seenLow.Count; si++)
                                        {
                                            string sn = seenLow[si];
                                            if (pl == sn || pl.StartsWith(sn + " ") || sn.StartsWith(pl + " "))
                                            {
                                                dup = true;
                                                break;
                                            }
                                        }
                                        if (!dup)
                                        {
                                            ri.PartnerNames.Add(pn);
                                            seenLow.Add(pl);
                                        }
                                    }
                                }
                            }
                            h.Relations.Add(ri);
                        }
                    }

                    _byCharId[charId] = h;
                    if (!string.IsNullOrEmpty(h.BodyFile) && !_byBodyFile.ContainsKey(h.BodyFile))
                    {
                        _byBodyFile[h.BodyFile] = h;
                    }
                }

                IsLoaded = true;
            }
            catch (Exception ex)
            {
                LoadError = ex.Message;
            }
        }

        private static HeroSkillInfo BuildTalentSkill(int id, Dictionary<int, Dictionary<string, string>> tals)
        {
            Dictionary<string, string> d;
            if (id <= 0 || !tals.TryGetValue(id, out d)) return null;
            return new HeroSkillInfo
            {
                Id = id,
                Name = CleanStr(GetStr(d, "name")),
                Description = CleanStr(GetStr(d, "description")),
                Star = GetInt(d, "star"),
                BaseValue = GetInt(d, "baseValue"),
                GrowValue = GetInt(d, "growValue"),
                Chance = GetInt(d, "chance"),
                Scope = GetInt(d, "scope")
            };
        }

        private static HeroSkillInfo BuildUltimateSkill(
            int id,
            int spCost,
            Dictionary<int, Dictionary<string, string>> ults,
            Dictionary<int, Dictionary<string, string>> stats)
        {
            Dictionary<string, string> d;
            if (id <= 0 || !ults.TryGetValue(id, out d)) return null;
            int stId = GetInt(d, "statusId");
            int stype = GetInt(d, "type");
            string stName = "";
            string stEffect = "";
            int stRound = 0;
            Dictionary<string, string> st;
            if (stId > 0 && stats.TryGetValue(stId, out st))
            {
                stName = CleanStr(GetStr(st, "name"));
                stEffect = DecodeStatusEffect(st);
                stRound = GetInt(st, "round");
            }
            return new HeroSkillInfo
            {
                Id = id,
                Name = CleanStr(GetStr(d, "name")),
                Description = CleanStr(GetStr(d, "description")),
                Star = GetInt(d, "star"),
                BaseValue = (stype == 3) ? 0 : GetInt(d, "baseValue"),
                GrowValue = (stype == 3) ? 0 : GetInt(d, "growValue"),
                Scope = GetInt(d, "scope"),
                Party = GetInt(d, "party"),
                SkillType = stype,
                StatusId = stId,
                StatusName = stName,
                StatusEffect = stEffect,
                StatusRound = stRound,
                StatusChance = GetInt(d, "statusChance"),
                SpCost = spCost
            };
        }

        public static string FormatGrowPerLv(int rawGrow, int evolvePlus = 0)
        {
            int clamped = Math.Max(0, Math.Min(4, evolvePlus));
            int scaled = rawGrow * (6 + clamped);
            if (scaled % 100 == 0) return (scaled / 100).ToString("N0") + "/lv";
            double val = scaled / 100.0;
            if (scaled % 10 == 0) return val.ToString("N1", System.Globalization.CultureInfo.InvariantCulture) + "/lv";
            return val.ToString("N2", System.Globalization.CultureInfo.InvariantCulture) + "/lv";
        }

        public static string FormatStatusTag(string effect, int chance, int round)
        {
            if (string.IsNullOrEmpty(effect)) return "";
            List<string> meta = new List<string>();
            if (chance > 0 && chance < 1000) meta.Add(FormatPm(chance));
            if (round > 0) meta.Add(round + "R");
            return meta.Count > 0 ? string.Format("{0} ({1})", effect, string.Join(" · ", meta.ToArray())) : effect;
        }

        private static string FormatPm(int v)
        {
            if (v % 10 == 0) return (v / 10) + "%";
            return (v / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        private static string DecodeStatusEffect(Dictionary<string, string> st)
        {
            List<KeyValuePair<int, int>> effs = new List<KeyValuePair<int, int>>();
            HashSet<int> eids = new HashSet<int>();
            for (int i = 1; i <= 4; i++)
            {
                int eid = GetInt(st, "effectId" + i);
                int ev = GetInt(st, "effectValue" + i);
                if (eid > 0)
                {
                    effs.Add(new KeyValuePair<int, int>(eid, ev));
                    eids.Add(eid);
                }
            }
            List<string> parts = new List<string>();
            if (eids.Contains(1) && eids.Contains(2) && eids.Contains(4) && eids.Contains(6))
                parts.Add("Freeze");
            else if (eids.Contains(1) && eids.Contains(2))
                parts.Add("Stun");
            else
            {
                if (eids.Contains(1)) parts.Add("Disarm");
                if (eids.Contains(2)) parts.Add("Silence");
                if (eids.Contains(4) && eids.Contains(6)) parts.Add("Weak");
                else if (eids.Contains(6)) parts.Add("Depressed");
            }
            if (eids.Contains(7)) parts.Add("Stealth");

            for (int i = 0; i < effs.Count; i++)
            {
                int eid = effs[i].Key;
                int ev = effs[i].Value;
                if (eid == 1 || eid == 2 || eid == 4 || eid == 6 || eid == 7) continue;
                switch (eid)
                {
                    case 8: parts.Add("+" + FormatPm(ev) + " HP"); break;
                    case 9: parts.Add("+" + ev + " SP"); break;
                    case 10: parts.Add((ev >= 0 ? "+" : "") + FormatPm(ev) + " ATK"); break;
                    case 11: parts.Add((ev >= 0 ? "+" : "") + FormatPm(ev) + " DEF"); break;
                    case 12: parts.Add((ev >= 0 ? "+" : "") + FormatPm(ev) + " Magic"); break;
                    case 24: parts.Add("+" + FormatPm(ev) + " DMG"); break;
                    case 25: parts.Add("+" + FormatPm(ev) + " ATK"); break;
                    case 26: parts.Add("+" + FormatPm(ev) + " Dodge"); break;
                    case 29: parts.Add("Purify"); break;
                    case 30: parts.Add("Immunity"); break;
                    case 32: parts.Add("Poison " + FormatPm(ev) + "/R"); break;
                    case 33: parts.Add("-" + ev + " SP"); break;
                    case 34: parts.Add("-" + FormatPm(ev) + " ATK"); break;
                    case 35: parts.Add("-" + FormatPm(ev) + " DEF"); break;
                    case 36: parts.Add("-" + FormatPm(ev) + " Magic"); break;
                    case 58:
                        int extra = ev - 1000;
                        parts.Add(extra > 0 ? ("+" + FormatPm(extra) + " DMG Taken") : ("Frost " + FormatPm(ev)));
                        break;
                    case 60:
                        int red = 1000 - ev;
                        parts.Add("-" + FormatPm(red) + " DMG Taken");
                        break;
                }
            }
            return string.Join(", ", parts.ToArray());
        }

        public static string GetScopeLabel(int scope, int party = 0)
        {
            bool isAlly = (party == 1);
            switch (scope)
            {
                case 1: return L10n.T("1 mục tiêu", "Single Target");
                case 2: return L10n.T("1 mục tiêu ngẫu nhiên", "Random 1 Target");
                case 3: return L10n.T("Ngẫu nhiên hàng trước", "Front Row Random");
                case 4: return L10n.T("Ngẫu nhiên hàng sau", "Back Row Random");
                case 5: return L10n.T("Ít máu nhất", "Lowest HP");
                case 6: return L10n.T("2 mục tiêu ngẫu nhiên", "Random 2 Targets");
                case 7: return isAlly ? L10n.T("3 đồng đội", "3 Allies") : L10n.T("3 mục tiêu ngẫu nhiên", "Random 3 Targets");
                case 8: return L10n.T("Hàng sau", "Back Row");
                case 9: return isAlly ? L10n.T("Đồng đội hàng trước", "Front Row Allies") : L10n.T("Hàng trước", "Front Row");
                case 10: return L10n.T("Hàng dọc", "Vertical Column");
                case 11: return L10n.T("2 mục tiêu ít máu nhất", "Lowest HP (2 Targets)");
                case 12:
                    if (isAlly) return L10n.T("Toàn bộ đồng đội", "All Allies");
                    if (party == 2) return L10n.T("Toàn bộ địch", "All Enemies");
                    return L10n.T("Toàn bộ mục tiêu", "All Targets");
                case 13: return L10n.T("Toàn bộ mục tiêu nam", "All Male Targets");
                case 14: return L10n.T("Toàn bộ mục tiêu nữ", "All Female Targets");
                case 15: return L10n.T("Bản thân", "Self");
                case 16: return L10n.T("Đồng đội cùng hàng dọc", "Same-Column Allies");
                case 17: return L10n.T("Đồng đội", "Allies");
                case 18: return L10n.T("Ưu tiên hàng sau", "Back Row First");
                default: return scope > 0 ? ("Scope #" + scope) : "";
            }
        }

        private static string ReadDecrypted(string assetsDir, string hash)
        {
            string p = Path.Combine(assetsDir, hash);
            if (!File.Exists(p)) return null;
            byte[] raw = File.ReadAllBytes(p);
            byte[] dec = TamgCrypto.DecodeAssetBytes(raw);
            return Encoding.UTF8.GetString(dec);
        }

        private static string CleanName(string a, string b)
        {
            string s = !string.IsNullOrEmpty(a) && a != "0" ? a : b;
            return (s ?? "").Trim();
        }

        private static string CleanStr(string s)
        {
            if (string.IsNullOrEmpty(s) || s == "0") return "";
            return s.Trim();
        }

        private static string GetStr(Dictionary<string, string> d, string key)
        {
            string v;
            return (d != null && d.TryGetValue(key, out v)) ? v : "";
        }

        private static int GetInt(Dictionary<string, string> d, string key)
        {
            string v;
            int n;
            if (d != null && d.TryGetValue(key, out v) && int.TryParse(v, out n)) return n;
            return 0;
        }

        /// <summary>
        /// Fast single-pass parser for Lua tables of the form:
        /// XmlName={[12345]={["key"]="val",["num"]=42}, ...}
        /// </summary>
        private static Dictionary<int, Dictionary<string, string>> ParseLuaIdTables(string lua)
        {
            Dictionary<int, Dictionary<string, string>> result = new Dictionary<int, Dictionary<string, string>>();
            if (string.IsNullOrEmpty(lua)) return result;

            int n = lua.Length;
            int i = lua.IndexOf('{');
            if (i < 0) return result;
            i++;

            while (i < n)
            {
                // Find next [id]={
                int lb = lua.IndexOf('[', i);
                if (lb < 0) break;
                int rb = lua.IndexOf(']', lb + 1);
                if (rb < 0) break;

                int entryId;
                string idStr = lua.Substring(lb + 1, rb - lb - 1).Trim();
                if (!int.TryParse(idStr, out entryId))
                {
                    i = rb + 1;
                    continue;
                }

                int eq = rb + 1;
                while (eq < n && char.IsWhiteSpace(lua[eq])) eq++;
                if (eq >= n || lua[eq] != '=') { i = rb + 1; continue; }
                eq++;
                while (eq < n && char.IsWhiteSpace(lua[eq])) eq++;
                if (eq >= n || lua[eq] != '{') { i = eq; continue; }

                // Parse inner { ... }
                int p = eq + 1;
                Dictionary<string, string> row = new Dictionary<string, string>(StringComparer.Ordinal);
                while (p < n)
                {
                    while (p < n && (char.IsWhiteSpace(lua[p]) || lua[p] == ',')) p++;
                    if (p >= n || lua[p] == '}') { p++; break; }

                    // Key: either ["key"] or bare key
                    string k = null;
                    if (lua[p] == '[')
                    {
                        p++;
                        if (p < n && (lua[p] == '"' || lua[p] == '\''))
                        {
                            k = ReadLuaString(lua, ref p);
                        }
                        while (p < n && lua[p] != ']') p++;
                        if (p < n) p++;
                    }
                    else
                    {
                        int ks = p;
                        while (p < n && lua[p] != '=' && lua[p] != '}' && !char.IsWhiteSpace(lua[p])) p++;
                        k = lua.Substring(ks, p - ks);
                    }

                    while (p < n && char.IsWhiteSpace(lua[p])) p++;
                    if (p >= n || lua[p] != '=')
                    {
                        while (p < n && lua[p] != ',' && lua[p] != '}') p++;
                        continue;
                    }
                    p++; // skip '='
                    while (p < n && char.IsWhiteSpace(lua[p])) p++;

                    // Value: string, nested table, or scalar
                    string val = "";
                    if (p < n && (lua[p] == '"' || lua[p] == '\''))
                    {
                        val = ReadLuaString(lua, ref p);
                    }
                    else if (p < n && lua[p] == '{')
                    {
                        int depth = 1;
                        p++;
                        while (p < n && depth > 0)
                        {
                            if (lua[p] == '"' || lua[p] == '\'') { ReadLuaString(lua, ref p); continue; }
                            if (lua[p] == '{') depth++;
                            else if (lua[p] == '}') depth--;
                            p++;
                        }
                    }
                    else
                    {
                        int vs = p;
                        while (p < n && lua[p] != ',' && lua[p] != '}' && !char.IsWhiteSpace(lua[p])) p++;
                        val = lua.Substring(vs, p - vs);
                    }

                    if (!string.IsNullOrEmpty(k)) row[k] = val;
                }

                result[entryId] = row;
                i = p;
            }

            return result;
        }

        private static string ReadLuaString(string s, ref int idx)
        {
            char quote = s[idx++];
            StringBuilder sb = new StringBuilder();
            int n = s.Length;
            while (idx < n)
            {
                char ch = s[idx++];
                if (ch == '\\' && idx < n)
                {
                    char esc = s[idx++];
                    if (esc == 'n') sb.Append('\n');
                    else if (esc == 'r') sb.Append('\r');
                    else if (esc == 't') sb.Append('\t');
                    else sb.Append(esc);
                }
                else if (ch == quote)
                {
                    break;
                }
                else
                {
                    sb.Append(ch);
                }
            }
            return sb.ToString();
        }
    }
}
