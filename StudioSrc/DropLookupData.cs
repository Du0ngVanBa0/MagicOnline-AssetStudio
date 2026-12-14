using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MagicOnlineAssetStudio
{
    public enum DropItemKind
    {
        Unknown = 0,
        Diamond = 1,
        Gold = 2,
        CharacterCard = 4,
        Equipment = 5,
        Prop = 6,
        CharacterFragment = 7
    }

    public class DropEntityInfo
    {
        public int Id;
        public string Name;
        public int Star;
        public string ImageRelPath;
    }

    public class BoxRewardEntry
    {
        public DropItemKind Kind;
        public int TemplateId;
        public int Amount;
    }

    public class QuestStageInfo
    {
        public int Difficulty; // 1=Normal, 2=Hard/Elite, 3=Nightmare/SSS
        public int ChapterId;
        public int ChapterNum;
        public string ChapterName;
        public int MapNum;
        public int MapOrder;
        public int ReqLevel;

        public int QuestId;
        public int StageNum;
        public string StageName;
        public int FightCount;
        public int Stamina;
        public int Exp;
        public int Gold;
        public string MonsterLevel;

        public List<StageDropEntry> AllDrops = new List<StageDropEntry>();

        public string DifficultyLabel
        {
            get
            {
                if (Difficulty == 1) return "Normal";
                if (Difficulty == 2) return "Hard / Elite";
                return "Nightmare (SSS)";
            }
        }

        public string MapPosLabel
        {
            get { return string.Format("Map {0}-{1}", MapNum, MapOrder); }
        }
    }

    public class StageDropEntry
    {
        public QuestStageInfo Stage;
        public string SlotName; // box1..box4 or bonus
        public bool IsBonus;
        public DropItemKind Kind;
        public int TemplateId;
        public string ItemName;
        public int ItemStar;
        public string ImageRelPath;
        public int Amount;

        public string KindLabel
        {
            get { return DropLookupDatabase.GetKindLabel(Kind); }
        }
    }

    public class DropTargetGroup
    {
        public DropItemKind Kind;
        public int TemplateId;
        public string Name;
        public int Star;
        public string ImageRelPath;
        public string SearchText;
        public List<StageDropEntry> Hits = new List<StageDropEntry>();

        public int CountHits(int diffFilter, bool includeBonus)
        {
            int c = 0;
            for (int i = 0; i < Hits.Count; i++)
            {
                StageDropEntry h = Hits[i];
                if (!includeBonus && h.IsBonus) continue;
                if (diffFilter > 0 && h.Stage.Difficulty != diffFilter) continue;
                c++;
            }
            return c;
        }
    }

    public class DropLookupDatabase
    {
        private const string HashChapter = "2577d80d65e5c1bd226d96865fbfe562";
        private const string HashCharacter = "57f93f1f14559cd6d2d3af6637f68920";
        private const string HashEquipment = "d75f3e5e90ac42027d9d6fb2f0c2a018";
        private const string HashProp = "6d39debb596318975a22f16a89f497a1";
        private const string HashQuest = "cc47a738c0f26150700b6a14a227d9f8";
        private const string HashBox = "769bcd1664174be385119f7463bb0d68";

        public bool IsLoaded { get; private set; }
        public string LoadError { get; private set; }
        public int TotalStages { get; private set; }
        public int TotalDropEntries { get; private set; }
        public List<DropTargetGroup> TargetGroups { get; private set; }
        public List<QuestStageInfo> AllStages { get; private set; }

        public DropLookupDatabase()
        {
            TargetGroups = new List<DropTargetGroup>();
            AllStages = new List<QuestStageInfo>();
        }

        public static string GetKindLabel(DropItemKind kind)
        {
            switch (kind)
            {
                case DropItemKind.CharacterFragment: return L10n.T("Mảnh tướng", "Hero Fragment");
                case DropItemKind.CharacterCard: return L10n.T("Tướng nguyên con", "Hero Card");
                case DropItemKind.Equipment: return L10n.T("Trang bị", "Equipment");
                case DropItemKind.Prop: return L10n.T("Đạo cụ", "Prop");
                case DropItemKind.Diamond: return L10n.T("Kim Cương", "Diamond");
                case DropItemKind.Gold: return L10n.T("Vàng", "Gold");
                default: return L10n.T("Khác", "Other");
            }
        }

        private class RawChapter
        {
            public int Id;
            public string Name;
            public int Map;
            public int Order;
            public int PlayerLevel;
        }

        private class RawQuest
        {
            public int QuestId;
            public int ChapterId;
            public string Name;
            public int FightCount;
            public int Power;
            public int Exp;
            public int Gold;
            public string MonsterLevel;
            public int Box1;
            public int Box2;
            public int Box3;
            public int Box4;
            public int Bonus;
        }

        public void Load(string assetsDir)
        {
            TargetGroups.Clear();
            AllStages.Clear();
            TotalStages = 0;
            TotalDropEntries = 0;
            LoadError = null;
            IsLoaded = false;

            try
            {
                string pChap = Path.Combine(assetsDir, HashChapter);
                string pChar = Path.Combine(assetsDir, HashCharacter);
                string pEquip = Path.Combine(assetsDir, HashEquipment);
                string pProp = Path.Combine(assetsDir, HashProp);
                string pQuest = Path.Combine(assetsDir, HashQuest);
                string pBox = Path.Combine(assetsDir, HashBox);

                if (!File.Exists(pQuest) || !File.Exists(pBox) || !File.Exists(pChap))
                {
                    LoadError = "Không tìm thấy đủ file dữ liệu XmlQuest / XmlBox / XmlChapter trong apk_decompiled/assets.";
                    return;
                }

                Dictionary<int, DropEntityInfo> chars = ParseCharacters(pChar);
                Dictionary<int, DropEntityInfo> equips = ParseEquips(pEquip);
                Dictionary<int, DropEntityInfo> props = ParseProps(pProp);
                Dictionary<int, RawChapter> chaps = ParseChapters(pChap);

                // Parse XmlQuest (only 191xxxx Normal and 222xxxx Hard/Elite;
                // Tab 3 Nightmare/SSS 322xxxx is dynamically cloned from 222xxxx in ResidentLayer:create(),
                // overriding the legacy unused 323xxxx entries!)
                List<RawQuest> rawQuests = ParseQuests(pQuest);

                HashSet<int> neededBoxIds = new HashSet<int>();
                for (int i = 0; i < rawQuests.Count; i++)
                {
                    RawQuest rq = rawQuests[i];
                    if (rq.Box1 > 0) neededBoxIds.Add(rq.Box1);
                    if (rq.Box2 > 0) neededBoxIds.Add(rq.Box2);
                    if (rq.Box3 > 0) neededBoxIds.Add(rq.Box3);
                    if (rq.Box4 > 0) neededBoxIds.Add(rq.Box4);
                    if (rq.Bonus > 0) neededBoxIds.Add(rq.Bonus);

                    if (rq.QuestId >= 2220101 && rq.QuestId <= 2226612)
                    {
                        if (rq.Box1 > 0) neededBoxIds.Add(rq.Box1 + 1000000);
                        if (rq.Box2 > 0) neededBoxIds.Add(rq.Box2 + 1000000);
                        if (rq.Box3 > 0) neededBoxIds.Add(rq.Box3 + 1000000);
                        if (rq.Box4 > 0) neededBoxIds.Add(rq.Box4 + 1000000);
                        if (rq.Bonus > 0) neededBoxIds.Add(rq.Bonus + 1000000);
                    }
                }

                Dictionary<int, List<BoxRewardEntry>> boxes = ParseBoxes(pBox, neededBoxIds);

                Dictionary<string, DropTargetGroup> groupMap = new Dictionary<string, DropTargetGroup>();

                for (int i = 0; i < rawQuests.Count; i++)
                {
                    RawQuest rq = rawQuests[i];
                    AddStageAndDrops(rq, false, chaps, boxes, chars, equips, props, groupMap);
                    if (rq.QuestId >= 2220101 && rq.QuestId <= 2226612)
                    {
                        AddStageAndDrops(rq, true, chaps, boxes, chars, equips, props, groupMap);
                    }
                }

                AllStages.Sort(delegate(QuestStageInfo a, QuestStageInfo b)
                {
                    int c = a.Difficulty.CompareTo(b.Difficulty);
                    if (c != 0) return c;
                    c = a.ChapterNum.CompareTo(b.ChapterNum);
                    if (c != 0) return c;
                    return a.StageNum.CompareTo(b.StageNum);
                });

                List<DropTargetGroup> groups = new List<DropTargetGroup>(groupMap.Values);
                for (int i = 0; i < groups.Count; i++)
                {
                    groups[i].Hits.Sort(delegate(StageDropEntry a, StageDropEntry b)
                    {
                        int c = a.IsBonus.CompareTo(b.IsBonus);
                        if (c != 0) return c;
                        c = a.Stage.Difficulty.CompareTo(b.Stage.Difficulty);
                        if (c != 0) return c;
                        c = a.Stage.ChapterNum.CompareTo(b.Stage.ChapterNum);
                        if (c != 0) return c;
                        return a.Stage.StageNum.CompareTo(b.Stage.StageNum);
                    });
                }

                groups.Sort(delegate(DropTargetGroup a, DropTargetGroup b)
                {
                    int ka = GetKindSortOrder(a.Kind);
                    int kb = GetKindSortOrder(b.Kind);
                    if (ka != kb) return ka.CompareTo(kb);
                    int c = b.Star.CompareTo(a.Star);
                    if (c != 0) return c;
                    return string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
                });

                TargetGroups = groups;
                TotalStages = AllStages.Count;
                IsLoaded = true;
            }
            catch (Exception ex)
            {
                LoadError = ex.Message;
            }
        }

        private static int GetKindSortOrder(DropItemKind k)
        {
            switch (k)
            {
                case DropItemKind.CharacterFragment: return 1;
                case DropItemKind.CharacterCard: return 2;
                case DropItemKind.Equipment: return 3;
                case DropItemKind.Prop: return 4;
                case DropItemKind.Diamond: return 5;
                case DropItemKind.Gold: return 6;
                default: return 9;
            }
        }

        private void AddStageAndDrops(
            RawQuest rq,
            bool asNightmare,
            Dictionary<int, RawChapter> chaps,
            Dictionary<int, List<BoxRewardEntry>> boxes,
            Dictionary<int, DropEntityInfo> chars,
            Dictionary<int, DropEntityInfo> equips,
            Dictionary<int, DropEntityInfo> props,
            Dictionary<string, DropTargetGroup> groupMap)
        {
            int effChapId = asNightmare ? (rq.ChapterId + 100) : rq.ChapterId;
            int effQuestId = asNightmare ? (rq.QuestId + 1000000) : rq.QuestId;
            int diff = (effChapId < 200) ? 1 : ((effChapId < 300) ? 2 : 3);

            RawChapter rc;
            if (!chaps.TryGetValue(rq.ChapterId, out rc))
            {
                rc = new RawChapter { Id = effChapId, Name = "Chapter " + (effChapId % 100), Map = 0, Order = 0, PlayerLevel = 0 };
            }

            int effFightCount = (diff == 1 && rq.FightCount == 99) ? 10 : rq.FightCount;
            int effExp = asNightmare ? ((rq.Exp * 13 + 5) / 10) : rq.Exp;
            int effGold = asNightmare ? ((rq.Gold * 13 + 5) / 10) : rq.Gold;

            QuestStageInfo st = new QuestStageInfo
            {
                Difficulty = diff,
                ChapterId = effChapId,
                ChapterNum = effChapId % 100,
                ChapterName = (rc.Name ?? "").Trim(),
                MapNum = rc.Map,
                MapOrder = rc.Order,
                ReqLevel = rc.PlayerLevel,
                QuestId = effQuestId,
                StageNum = effQuestId % 100,
                StageName = (rq.Name ?? "").Trim(),
                FightCount = effFightCount,
                Stamina = rq.Power,
                Exp = effExp,
                Gold = effGold,
                MonsterLevel = rq.MonsterLevel
            };

            int shift = asNightmare ? 1000000 : 0;
            int[] boxIds = new int[]
            {
                rq.Box1 > 0 ? rq.Box1 + shift : 0,
                rq.Box2 > 0 ? rq.Box2 + shift : 0,
                rq.Box3 > 0 ? rq.Box3 + shift : 0,
                rq.Box4 > 0 ? rq.Box4 + shift : 0,
                rq.Bonus > 0 ? rq.Bonus + shift : 0
            };
            string[] slotNames = new string[] { "box1", "box2", "box3", "box4", "bonus" };

            for (int s = 0; s < boxIds.Length; s++)
            {
                int bid = boxIds[s];
                if (bid <= 0) continue;
                List<BoxRewardEntry> rewards;
                if (!boxes.TryGetValue(bid, out rewards)) continue;

                for (int r = 0; r < rewards.Count; r++)
                {
                    BoxRewardEntry rw = rewards[r];
                    DropEntityInfo ent = ResolveEntity(rw.Kind, rw.TemplateId, chars, equips, props);

                    StageDropEntry hit = new StageDropEntry
                    {
                        Stage = st,
                        SlotName = slotNames[s],
                        IsBonus = (s == 4),
                        Kind = rw.Kind,
                        TemplateId = rw.TemplateId,
                        ItemName = ent.Name,
                        ItemStar = ent.Star,
                        ImageRelPath = ent.ImageRelPath,
                        Amount = rw.Amount
                    };

                    st.AllDrops.Add(hit);
                    TotalDropEntries++;

                    string gKey = ((int)rw.Kind).ToString() + ":" + rw.TemplateId.ToString();
                    DropTargetGroup grp;
                    if (!groupMap.TryGetValue(gKey, out grp))
                    {
                        grp = new DropTargetGroup
                        {
                            Kind = rw.Kind,
                            TemplateId = rw.TemplateId,
                            Name = ent.Name,
                            Star = ent.Star,
                            ImageRelPath = ent.ImageRelPath,
                            SearchText = (ent.Name + " " + rw.TemplateId + " " + ent.Star + "s " + ent.Star + "★ " + GetKindLabel(rw.Kind)).ToLowerInvariant()
                        };
                        groupMap[gKey] = grp;
                    }
                    grp.Hits.Add(hit);
                }
            }

            AllStages.Add(st);
        }

        private static DropEntityInfo ResolveEntity(
            DropItemKind kind,
            int templateId,
            Dictionary<int, DropEntityInfo> chars,
            Dictionary<int, DropEntityInfo> equips,
            Dictionary<int, DropEntityInfo> props)
        {
            DropEntityInfo info;
            if ((kind == DropItemKind.CharacterFragment || kind == DropItemKind.CharacterCard) && chars.TryGetValue(templateId, out info))
            {
                return info;
            }
            if (kind == DropItemKind.Equipment && equips.TryGetValue(templateId, out info))
            {
                return info;
            }
            if (props.TryGetValue(templateId, out info))
            {
                return info;
            }
            if (kind == DropItemKind.Diamond)
            {
                return new DropEntityInfo { Id = templateId, Name = "Diamond (Kim Cương)", Star = 5, ImageRelPath = "images/bigProp/zuanshi.png" };
            }
            if (kind == DropItemKind.Gold)
            {
                return new DropEntityInfo { Id = templateId, Name = "Gold (Vàng)", Star = 3, ImageRelPath = "images/bigProp/jinbi.png" };
            }
            return new DropEntityInfo { Id = templateId, Name = "Item #" + templateId, Star = 0, ImageRelPath = "" };
        }

        // =========================================================================
        // FAST SINGLE-PASS LUA TABLE PARSERS (handles both ["key"]=val and key=val)
        // =========================================================================

        private delegate void LuaEntryCallback(int id, string body);

        private static void ScanLuaTableEntries(string filePath, LuaEntryCallback onEntry, HashSet<int> filterIds)
        {
            if (!File.Exists(filePath)) return;
            string text = File.ReadAllText(filePath, Encoding.UTF8);
            int len = text.Length;
            int i = text.IndexOf('{');
            if (i < 0) return;
            i++;

            while (i < len)
            {
                int lb = text.IndexOf('[', i);
                if (lb < 0) break;

                int rb = lb + 1;
                while (rb < len && text[rb] >= '0' && text[rb] <= '9') rb++;
                if (rb == lb + 1 || rb >= len || text[rb] != ']')
                {
                    i = lb + 1;
                    continue;
                }

                int eq = rb + 1;
                while (eq < len && char.IsWhiteSpace(text[eq])) eq++;
                if (eq >= len || text[eq] != '=')
                {
                    i = rb + 1;
                    continue;
                }

                int ob = eq + 1;
                while (ob < len && char.IsWhiteSpace(text[ob])) ob++;
                if (ob >= len || text[ob] != '{')
                {
                    i = eq + 1;
                    continue;
                }

                // Scan until matching '}' while respecting quotes
                int depth = 1;
                int p = ob + 1;
                bool inStr = false;
                while (p < len && depth > 0)
                {
                    char ch = text[p];
                    if (inStr)
                    {
                        if (ch == '\\' && p + 1 < len) p++;
                        else if (ch == '"') inStr = false;
                    }
                    else
                    {
                        if (ch == '"') inStr = true;
                        else if (ch == '{') depth++;
                        else if (ch == '}') depth--;
                    }
                    p++;
                }

                if (depth != 0) break;

                int id;
                if (int.TryParse(text.Substring(lb + 1, rb - lb - 1), out id))
                {
                    if (filterIds == null || filterIds.Contains(id))
                    {
                        string body = text.Substring(ob + 1, (p - 1) - (ob + 1));
                        onEntry(id, body);
                    }
                }
                i = p;
            }
        }

        private static int FindFieldValueStart(string body, string key)
        {
            // Match ["key"]=
            string qKey = "[\"" + key + "\"]=";
            int idx = body.IndexOf(qKey, StringComparison.Ordinal);
            if (idx >= 0) return idx + qKey.Length;

            // Match bare key= (for XmlEquipment)
            string bKey = key + "=";
            int pos = 0;
            while (pos < body.Length)
            {
                int found = body.IndexOf(bKey, pos, StringComparison.Ordinal);
                if (found < 0) return -1;
                if (found == 0 || body[found - 1] == ',' || body[found - 1] == '{' || char.IsWhiteSpace(body[found - 1]))
                {
                    return found + bKey.Length;
                }
                pos = found + 1;
            }
            return -1;
        }

        private static int GetLuaInt(string body, string key)
        {
            int p = FindFieldValueStart(body, key);
            if (p < 0) return 0;
            while (p < body.Length && char.IsWhiteSpace(body[p])) p++;
            int start = p;
            if (p < body.Length && body[p] == '-') p++;
            while (p < body.Length && body[p] >= '0' && body[p] <= '9') p++;
            if (p == start) return 0;
            int val;
            int.TryParse(body.Substring(start, p - start), out val);
            return val;
        }

        private static string GetLuaNumberStr(string body, string key)
        {
            int p = FindFieldValueStart(body, key);
            if (p < 0) return "0";
            while (p < body.Length && char.IsWhiteSpace(body[p])) p++;
            int start = p;
            while (p < body.Length && ((body[p] >= '0' && body[p] <= '9') || body[p] == '.' || body[p] == '-')) p++;
            if (p == start) return "0";
            return body.Substring(start, p - start);
        }

        private static string GetLuaString(string body, string key)
        {
            int p = FindFieldValueStart(body, key);
            if (p < 0) return "";
            while (p < body.Length && char.IsWhiteSpace(body[p])) p++;
            if (p >= body.Length || body[p] != '"') return "";
            p++;
            StringBuilder sb = new StringBuilder();
            while (p < body.Length)
            {
                char ch = body[p];
                if (ch == '\\' && p + 1 < body.Length)
                {
                    p++;
                    sb.Append(body[p]);
                }
                else if (ch == '"')
                {
                    break;
                }
                else
                {
                    sb.Append(ch);
                }
                p++;
            }
            return sb.ToString();
        }

        private static Dictionary<int, DropEntityInfo> ParseCharacters(string path)
        {
            Dictionary<int, DropEntityInfo> map = new Dictionary<int, DropEntityInfo>();
            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                string nick = GetLuaString(body, "nickname");
                int star = GetLuaInt(body, "star");
                string img = GetLuaString(body, "body");
                map[id] = new DropEntityInfo
                {
                    Id = id,
                    Name = string.IsNullOrEmpty(nick) ? ("Hero #" + id) : nick.Trim(),
                    Star = star,
                    ImageRelPath = string.IsNullOrEmpty(img) ? "" : ("images/face/" + img)
                };
            }, null);
            return map;
        }

        private static Dictionary<int, DropEntityInfo> ParseEquips(string path)
        {
            Dictionary<int, DropEntityInfo> map = new Dictionary<int, DropEntityInfo>();
            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                string name = GetLuaString(body, "name");
                int star = GetLuaInt(body, "star");
                string img = GetLuaString(body, "image");
                map[id] = new DropEntityInfo
                {
                    Id = id,
                    Name = string.IsNullOrEmpty(name) ? ("Equip #" + id) : name.Trim(),
                    Star = star,
                    ImageRelPath = string.IsNullOrEmpty(img) ? "" : ("images/bigEquip/" + img)
                };
            }, null);
            return map;
        }

        private static Dictionary<int, DropEntityInfo> ParseProps(string path)
        {
            Dictionary<int, DropEntityInfo> map = new Dictionary<int, DropEntityInfo>();
            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                string name = GetLuaString(body, "name");
                int star = GetLuaInt(body, "star");
                string img = GetLuaString(body, "image");
                map[id] = new DropEntityInfo
                {
                    Id = id,
                    Name = string.IsNullOrEmpty(name) ? ("Prop #" + id) : name.Trim(),
                    Star = star,
                    ImageRelPath = string.IsNullOrEmpty(img) ? "" : ("images/bigProp/" + img)
                };
            }, null);
            return map;
        }

        private static Dictionary<int, RawChapter> ParseChapters(string path)
        {
            Dictionary<int, RawChapter> map = new Dictionary<int, RawChapter>();
            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                if (id >= 300) return; // Tab 3 chapters are cloned from 201..266
                map[id] = new RawChapter
                {
                    Id = id,
                    Name = GetLuaString(body, "name"),
                    Map = GetLuaInt(body, "map"),
                    Order = GetLuaInt(body, "order"),
                    PlayerLevel = GetLuaInt(body, "playerLevel")
                };
            }, null);
            return map;
        }

        private static List<RawQuest> ParseQuests(string path)
        {
            List<RawQuest> list = new List<RawQuest>();
            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                if (id >= 3000000) return; // Skip legacy unused 323xxxx quests
                list.Add(new RawQuest
                {
                    QuestId = id,
                    ChapterId = GetLuaInt(body, "chapterId"),
                    Name = GetLuaString(body, "name"),
                    FightCount = GetLuaInt(body, "fightCount"),
                    Power = GetLuaInt(body, "power"),
                    Exp = GetLuaInt(body, "exp"),
                    Gold = GetLuaInt(body, "gold"),
                    MonsterLevel = GetLuaNumberStr(body, "monsterLevel"),
                    Box1 = GetLuaInt(body, "box1"),
                    Box2 = GetLuaInt(body, "box2"),
                    Box3 = GetLuaInt(body, "box3"),
                    Box4 = GetLuaInt(body, "box4"),
                    Bonus = GetLuaInt(body, "bonus")
                });
            }, null);
            return list;
        }

        private static Dictionary<int, List<BoxRewardEntry>> ParseBoxes(string path, HashSet<int> neededBoxIds)
        {
            Dictionary<int, List<BoxRewardEntry>> map = new Dictionary<int, List<BoxRewardEntry>>();
            string[] tKeys = new string[] { "type1", "type2", "type3", "type4", "type5", "type6" };
            string[] idKeys = new string[] { "templateId1", "templateId2", "templateId3", "templateId4", "templateId5", "templateId6" };
            string[] aKeys = new string[] { "amount1", "amount2", "amount3", "amount4", "amount5", "amount6" };

            ScanLuaTableEntries(path, delegate(int id, string body)
            {
                List<BoxRewardEntry> items = null;
                for (int k = 0; k < 6; k++)
                {
                    int t = GetLuaInt(body, tKeys[k]);
                    if (t <= 0) continue;
                    int tid = GetLuaInt(body, idKeys[k]);
                    int amt = GetLuaInt(body, aKeys[k]);
                    if (items == null) items = new List<BoxRewardEntry>();
                    items.Add(new BoxRewardEntry
                    {
                        Kind = (DropItemKind)t,
                        TemplateId = tid,
                        Amount = amt
                    });
                }
                if (items != null) map[id] = items;
            }, neededBoxIds);
            return map;
        }
    }
}
