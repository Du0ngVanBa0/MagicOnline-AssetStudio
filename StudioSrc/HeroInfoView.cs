using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace MagicOnlineAssetStudio
{
    public class HeroInfoPanel : Panel
    {
        private HeroFullInfo _hero;
        private int _evolvePlus = 0;
        private readonly Panel _content;

        public int EvolvePlus { get { return _evolvePlus; } }

        public HeroInfoPanel()
        {
            BackColor = Color.White;
            AutoScroll = true;
            DoubleBuffered = true;

            _content = new Panel
            {
                Location = new Point(0, 0),
                Width = 300,
                Height = 100,
                BackColor = Color.White
            };
            Controls.Add(_content);

            Resize += delegate
            {
                if (_hero != null) RebuildLayout();
            };
        }

        public void SetHero(HeroFullInfo hero)
        {
            _hero = hero;
            _evolvePlus = 0;
            AutoScrollPosition = new Point(0, 0);
            RebuildLayout();
        }

        private void RebuildLayout()
        {
            _content.SuspendLayout();
            _content.Controls.Clear();

            int availW = Math.Max(240, ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 8);
            _content.Width = availW;

            if (_hero == null)
            {
                Label empty = new Label
                {
                    Text = L10n.T(
                        "Chọn một tướng trong danh mục Nhân vật để xem đầy đủ chỉ số, kỹ năng, nội tại Awake và kích duyên.",
                        "Select a hero in the Heroes category to view full stats, skills, Awaken passives, and Fate bonds."),
                    Font = new Font("Segoe UI", 9.5f),
                    ForeColor = UiTheme.TextMuted,
                    Location = new Point(8, 16),
                    Width = availW - 16,
                    Height = 60
                };
                _content.Controls.Add(empty);
                _content.Height = 90;
                _content.ResumeLayout();
                return;
            }

            int y = 4;
            y = BuildHeaderSection(y, availW);
            y = BuildStatsSection(y, availW);
            y = BuildSkillsSection(y, availW);
            y = BuildAwakenSection(y, availW);
            y = BuildRelationsSection(y, availW);

            _content.Height = y + 12;
            _content.ResumeLayout();
        }

        private int BuildHeaderSection(int y, int w)
        {
            Panel box = CreateSectionCard(y, w, UiTheme.SoftBg, UiTheme.CardBorder);
            int pad = 10;
            int iy = 8;

            Label lblName = new Label
            {
                Text = _hero.Name,
                Font = new Font("Segoe UI", 12.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Location = new Point(pad, iy),
                Width = w - pad * 2,
                AutoSize = false,
                Height = 26,
                UseMnemonic = false
            };
            box.Controls.Add(lblName);
            iy += 28;

            // Badges row
            FlowLayoutPanel badges = new FlowLayoutPanel
            {
                Location = new Point(pad, iy),
                Width = w - pad * 2,
                AutoSize = true,
                MaximumSize = new Size(w - pad * 2, 0),
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            badges.Controls.Add(MakePill(_hero.Star + "★", StarBg(_hero.Star), StarFg(_hero.Star)));
            if (!string.IsNullOrEmpty(_hero.Quality))
            {
                badges.Controls.Add(MakePill(_hero.Quality, UiTheme.DarkBtnBg, Color.White));
            }
            badges.Controls.Add(MakePill(_hero.CareerLabel, CareerBg(_hero.Career), CareerFg(_hero.Career)));
            if (!string.IsNullOrEmpty(_hero.Race))
            {
                badges.Controls.Add(MakePill(_hero.Race, Color.White, UiTheme.TextMuted));
            }
            if (_hero.TopStar > _hero.BottomStar)
            {
                badges.Controls.Add(MakePill(string.Format("{0}★→{1}★", _hero.BottomStar, _hero.TopStar), Color.White, UiTheme.PrimarySoftFg));
            }

            box.Controls.Add(badges);
            badges.PerformLayout();
            iy += Math.Max(26, badges.PreferredSize.Height) + 6;

            string metaLine = string.Format("ID: {0}  •  RoleID: {1}", _hero.CharId, _hero.RoleId);
            if (!string.IsNullOrEmpty(_hero.Source))
            {
                metaLine += "  •  " + L10n.T("Nguồn: ", "Source: ") + _hero.Source;
            }
            iy = AddWrappedLabel(box, metaLine, new Font("Segoe UI", 8.25f), UiTheme.TextMuted, pad, iy, w - pad * 2) + 4;

            if (!string.IsNullOrEmpty(_hero.Description) &&
                !_hero.Description.Equals(_hero.Name, StringComparison.OrdinalIgnoreCase))
            {
                iy = AddWrappedLabel(box, _hero.Description, new Font("Segoe UI", 8.5f, FontStyle.Italic), UiTheme.TextMain, pad, iy, w - pad * 2) + 4;
            }

            box.Height = iy + 6;
            _content.Controls.Add(box);
            return y + box.Height + 10;
        }

        private int BuildStatsSection(int y, int w)
        {
            y = AddSectionTitle(y, w, L10n.T("CHỈ SỐ CƠ BẢN & TĂNG TRƯỞNG", "BASE STATS & GROWTH"));

            Panel box = CreateSectionCard(y, w, Color.White, UiTheme.CardBorder);
            int pad = 10;

            // Evolve +0 .. +4 switcher (matches CUpstarLayer.lua: rawGrow * (60 + plus * 10) / 1000)
            FlowLayoutPanel evoBar = new FlowLayoutPanel
            {
                Location = new Point(pad, 8),
                Width = w - pad * 2,
                Height = 26,
                BackColor = Color.Transparent,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            Label lblEvo = new Label
            {
                Text = "Evolve:",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                AutoSize = true,
                Margin = new Padding(0, 4, 6, 0)
            };
            evoBar.Controls.Add(lblEvo);
            for (int step = 0; step <= 4; step++)
            {
                int capturedStep = step;
                bool active = (_evolvePlus == step);
                Button btn = new Button
                {
                    Text = "+" + step,
                    Font = new Font("Segoe UI", 8f, FontStyle.Bold),
                    Size = new Size(34, 22),
                    FlatStyle = FlatStyle.Flat,
                    BackColor = active ? UiTheme.Primary : UiTheme.SoftBg,
                    ForeColor = active ? Color.White : UiTheme.TextMain,
                    Cursor = Cursors.Hand,
                    Margin = new Padding(0, 1, 4, 0)
                };
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = active ? UiTheme.Primary : UiTheme.SoftBorder;
                btn.Click += delegate
                {
                    if (_evolvePlus == capturedStep) return;
                    Point scrollPos = new Point(-AutoScrollPosition.X, -AutoScrollPosition.Y);
                    _evolvePlus = capturedStep;
                    RebuildLayout();
                    AutoScrollPosition = scrollPos;
                };
                evoBar.Controls.Add(btn);
            }
            box.Controls.Add(evoBar);

            int topTilesY = 38;
            int colW = (w - pad * 3) / 2;
            int tileH = 44;

            AddStatTile(box, pad, topTilesY, colW, tileH, "HP", _hero.HpBase, _hero.HpGrow, Color.FromArgb(22, 163, 74));
            AddStatTile(box, pad * 2 + colW, topTilesY, colW, tileH, "ATK", _hero.AttBase, _hero.AttGrow, Color.FromArgb(220, 38, 38));
            AddStatTile(box, pad, topTilesY + tileH + 8, colW, tileH, "DEF", _hero.DefBase, _hero.DefGrow, Color.FromArgb(37, 99, 235));
            AddStatTile(box, pad * 2 + colW, topTilesY + tileH + 8, colW, tileH, "Magic", _hero.MpBase, _hero.MpGrow, Color.FromArgb(147, 51, 234));

            int iy = topTilesY + (tileH + 8) * 2;

            List<string> sec = new List<string>();
            if (_hero.Sp > 0) sec.Add("SP: " + _hero.Sp);
            if (_hero.Critical > 0) sec.Add("Crit: " + FormatPermille(_hero.Critical));
            if (_hero.Dodge > 0) sec.Add("Dodge: " + FormatPermille(_hero.Dodge));
            if (_hero.Hit > 0) sec.Add("Hit: " + FormatPermille(_hero.Hit));
            if (_hero.Blocking > 0) sec.Add("Block: " + FormatPermille(_hero.Blocking));
            if (_hero.Toughness > 0) sec.Add("Tough: " + FormatPermille(_hero.Toughness));
            if (_hero.Parry > 0) sec.Add("Parry: " + FormatPermille(_hero.Parry));

            if (sec.Count > 0)
            {
                FlowLayoutPanel secFlow = new FlowLayoutPanel
                {
                    Location = new Point(pad, iy),
                    Width = w - pad * 2,
                    AutoSize = true,
                    MaximumSize = new Size(w - pad * 2, 0),
                    BackColor = Color.Transparent
                };
                for (int i = 0; i < sec.Count; i++)
                {
                    secFlow.Controls.Add(MakePill(sec[i], UiTheme.SoftBg, UiTheme.TextMain));
                }
                box.Controls.Add(secFlow);
                secFlow.PerformLayout();
                iy += Math.Max(24, secFlow.PreferredSize.Height) + 6;
            }

            box.Height = iy + 6;
            _content.Controls.Add(box);
            return y + box.Height + 10;
        }

        private int BuildSkillsSection(int y, int w)
        {
            y = AddSectionTitle(y, w, L10n.T("KỸ NĂNG (SKILLS)", "SKILLS"));

            if (_hero.UltimateSkill != null)
            {
                HeroSkillInfo u = _hero.UltimateSkill;
                List<string> tags = new List<string>();
                if (u.SpCost > 0) tags.Add("SP " + u.SpCost);
                if (u.SkillType == 2 && u.BaseValue <= 0) tags.Add(L10n.T("Hồi máu", "Heal"));
                else if (u.SkillType == 3) tags.Add("Buff");
                else if (u.SkillType == 4) tags.Add(L10n.T("Khống chế", "Control"));
                if (u.BaseValue > 0 && u.SkillType != 3)
                {
                    string pfx = (u.SkillType == 2) ? L10n.T("Hồi máu ", "Heal ") : "DMG ";
                    tags.Add(string.Format("{0}{1}%", pfx, u.BaseValue));
                }
                if (u.SkillType != 3) tags.Add("Magic");
                string sc = HeroInfoDatabase.GetScopeLabel(u.Scope, u.Party);
                if (!string.IsNullOrEmpty(sc)) tags.Add(sc);
                if (!string.IsNullOrEmpty(u.StatusEffect) && u.StatusChance > 0)
                {
                    tags.Add(HeroInfoDatabase.FormatStatusTag(u.StatusEffect, u.StatusChance, u.StatusRound));
                }
                y = AddSkillCard(y, w, L10n.T("ULTIMATE (NỘ)", "ULTIMATE"), u.Name, u.Description, tags,
                    UiTheme.WarnSoftBg, UiTheme.WarnSoftFg, Color.FromArgb(245, 158, 11));
            }

            if (_hero.TalentSkill != null)
            {
                HeroSkillInfo t = _hero.TalentSkill;
                List<string> tags = new List<string>();
                if (t.Chance > 0) tags.Add(L10n.T("Tỉ lệ ", "Chance ") + FormatPermille(t.Chance));
                if (t.BaseValue > 0)
                {
                    tags.Add(string.Format("DMG {0}%", t.BaseValue));
                }
                tags.Add("Magic");
                string sc = HeroInfoDatabase.GetScopeLabel(t.Scope, 0);
                if (!string.IsNullOrEmpty(sc)) tags.Add(sc);
                y = AddSkillCard(y, w, L10n.T("NỘI TẠI / TALENT", "TALENT SKILL"), t.Name, t.Description, tags,
                    UiTheme.PrimarySoftBg, UiTheme.PrimarySoftFg, UiTheme.Primary);
            }

            if (_hero.NormalSkill != null)
            {
                HeroSkillInfo nm = _hero.NormalSkill;
                y = AddSkillCard(y, w, L10n.T("ĐÁNH THƯỜNG", "NORMAL"), nm.Name, nm.Description, new List<string> { "ATK" },
                    UiTheme.SoftBg, UiTheme.TextMuted, UiTheme.SoftBorder);
            }

            return y + 2;
        }

        private int BuildAwakenSection(int y, int w)
        {
            string title = string.Format("{0} ({1})",
                L10n.T("THỨC TỈNH / NỘI TẠI AWAKE", "AWAKEN PASSIVES"),
                _hero.Awakens.Count);
            y = AddSectionTitle(y, w, title);

            if (_hero.Awakens.Count == 0)
            {
                Panel empty = CreateSectionCard(y, w, UiTheme.SoftBg, UiTheme.CardBorder);
                int h = AddWrappedLabel(empty, L10n.T("Tướng này không có kỹ năng Thức Tỉnh (Awake).", "This hero has no Awaken skills."),
                    new Font("Segoe UI", 8.75f), UiTheme.TextMuted, 10, 10, w - 20);
                empty.Height = h + 10;
                _content.Controls.Add(empty);
                return y + empty.Height + 10;
            }

            Panel box = CreateSectionCard(y, w, Color.White, UiTheme.CardBorder);
            int pad = 10;
            int iy = 8;

            for (int i = 0; i < _hero.Awakens.Count; i++)
            {
                HeroAwakenInfo a = _hero.Awakens[i];
                bool unlocked = (_hero.Star * 10 + _evolvePlus >= a.RawLevel);

                if (i > 0)
                {
                    Panel sep = new Panel
                    {
                        Location = new Point(pad, iy),
                        Width = w - pad * 2,
                        Height = 1,
                        BackColor = UiTheme.Hairline
                    };
                    box.Controls.Add(sep);
                    iy += 8;
                }

                // Milestone badge + Skill name
                Color badgeBg = unlocked ? UiTheme.SuccessSoftBg : UiTheme.SoftBg;
                Color badgeFg = unlocked ? UiTheme.SuccessSoftFg : UiTheme.TextMuted;
                Label pill = MakePill(a.UnlockLabel, badgeBg, badgeFg);
                pill.Location = new Point(pad, iy);
                box.Controls.Add(pill);

                int textLeft = pad + pill.Width + 6;
                int textW = Math.Max(80, w - textLeft - pad);
                string header = string.Format("{0}  [{1}]", a.Name, a.TypeLabel);
                int afterHeader = AddWrappedLabel(
                    box,
                    header,
                    new Font("Segoe UI", 8.75f, FontStyle.Bold),
                    unlocked ? UiTheme.TextMain : UiTheme.TextMuted,
                    textLeft,
                    iy + 1,
                    textW);

                iy = Math.Max(iy + pill.Height + 2, afterHeader + 2);
                iy = AddWrappedLabel(
                    box,
                    a.Description,
                    new Font("Segoe UI", 8.5f),
                    unlocked ? UiTheme.TextMuted : UiTheme.TextSubtle,
                    pad + 2,
                    iy,
                    w - pad * 2 - 2) + 7;
            }

            box.Height = iy + 4;
            _content.Controls.Add(box);
            return y + box.Height + 10;
        }

        private int BuildRelationsSection(int y, int w)
        {
            string title = string.Format("{0} ({1})",
                L10n.T("KÍCH DUYÊN (FATE / BONDS)", "FATE BONDS"),
                _hero.Relations.Count);
            y = AddSectionTitle(y, w, title);

            if (_hero.Relations.Count == 0)
            {
                Panel empty = CreateSectionCard(y, w, UiTheme.SoftBg, UiTheme.CardBorder);
                int h = AddWrappedLabel(empty, L10n.T("Tướng này không có kích duyên.", "This hero has no Fate bonds."),
                    new Font("Segoe UI", 8.75f), UiTheme.TextMuted, 10, 10, w - 20);
                empty.Height = h + 10;
                _content.Controls.Add(empty);
                return y + empty.Height + 10;
            }

            Panel box = CreateSectionCard(y, w, Color.White, UiTheme.CardBorder);
            int pad = 10;
            int iy = 8;

            for (int i = 0; i < _hero.Relations.Count; i++)
            {
                HeroRelationInfo r = _hero.Relations[i];
                if (i > 0)
                {
                    Panel sep = new Panel
                    {
                        Location = new Point(pad, iy),
                        Width = w - pad * 2,
                        Height = 1,
                        BackColor = UiTheme.Hairline
                    };
                    box.Controls.Add(sep);
                    iy += 8;
                }

                string kindTag = (r.Type == 2) ? L10n.T("Trang bị", "Equip") : L10n.T("Tướng", "Hero");
                Color tagBg = (r.Type == 2) ? UiTheme.WarnSoftBg : UiTheme.PrimarySoftBg;
                Color tagFg = (r.Type == 2) ? UiTheme.WarnSoftFg : UiTheme.PrimarySoftFg;

                Label pillType = MakePill(kindTag, tagBg, tagFg);
                pillType.Location = new Point(pad, iy);
                box.Controls.Add(pillType);

                Label pillBonus = MakePill(r.BonusSummary, UiTheme.SuccessSoftBg, UiTheme.SuccessSoftFg);
                pillBonus.Location = new Point(Math.Max(pad + pillType.Width + 6, w - pad - pillBonus.Width), iy);
                box.Controls.Add(pillBonus);

                int nameX = pad + pillType.Width + 6;
                int nameW = Math.Max(60, pillBonus.Left - nameX - 4);
                int afterName = AddWrappedLabel(box, r.Name, new Font("Segoe UI", 9f, FontStyle.Bold), UiTheme.TextMain, nameX, iy + 1, nameW);

                iy = Math.Max(iy + pillType.Height + 3, afterName + 2);
                string reqLine = (r.Type == 2 ? L10n.T("Trang bị: ", "Equip: ") : L10n.T("Cùng ra trận: ", "Deploy with: ")) + r.RequirementSummary;
                iy = AddWrappedLabel(box, reqLine, new Font("Segoe UI", 8.5f), UiTheme.TextMuted, pad + 2, iy, w - pad * 2 - 2) + 7;
            }

            box.Height = iy + 4;
            _content.Controls.Add(box);
            return y + box.Height + 10;
        }

        private int AddSkillCard(int y, int w, string badge, string name, string desc, List<string> metaTags, Color badgeBg, Color badgeFg, Color stripeColor)
        {
            Panel box = CreateSectionCard(y, w, Color.White, UiTheme.CardBorder);

            Panel stripe = new Panel
            {
                Location = new Point(1, 1),
                Width = 4,
                Height = 60,
                BackColor = stripeColor
            };
            box.Controls.Add(stripe);

            int pad = 12;
            int iy = 8;

            Label pill = MakePill(badge, badgeBg, badgeFg);
            pill.Location = new Point(pad, iy);
            box.Controls.Add(pill);

            int nameX = pad + pill.Width + 6;
            int afterName = AddWrappedLabel(box, name, new Font("Segoe UI", 9.5f, FontStyle.Bold), UiTheme.TextMain, nameX, iy + 1, Math.Max(80, w - nameX - pad));
            iy = Math.Max(iy + pill.Height + 4, afterName + 3);

            if (metaTags != null && metaTags.Count > 0)
            {
                FlowLayoutPanel flow = new FlowLayoutPanel
                {
                    Location = new Point(pad, iy),
                    Width = w - pad * 2,
                    AutoSize = true,
                    MaximumSize = new Size(w - pad * 2, 0),
                    BackColor = Color.Transparent
                };
                for (int i = 0; i < metaTags.Count; i++)
                {
                    flow.Controls.Add(MakePill(metaTags[i], UiTheme.SoftBg, UiTheme.TextMuted));
                }
                box.Controls.Add(flow);
                flow.PerformLayout();
                iy += Math.Max(22, flow.PreferredSize.Height) + 4;
            }

            if (!string.IsNullOrEmpty(desc))
            {
                iy = AddWrappedLabel(box, desc, new Font("Segoe UI", 8.75f), UiTheme.TextMain, pad, iy, w - pad * 2) + 6;
            }

            box.Height = iy + 4;
            stripe.Height = box.Height - 2;
            _content.Controls.Add(box);
            return y + box.Height + 8;
        }

        private void AddStatTile(Panel parent, int x, int y, int w, int h, string label, int baseVal, int growVal, Color accent)
        {
            Panel tile = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = UiTheme.SoftBg
            };
            Panel bar = new Panel { Location = new Point(0, 0), Size = new Size(3, h), BackColor = accent };
            Label lName = new Label
            {
                Text = label,
                Font = new Font("Segoe UI", 7.75f, FontStyle.Bold),
                ForeColor = accent,
                Location = new Point(8, 4),
                AutoSize = true
            };
            Label lVal = new Label
            {
                Text = string.Format("{0:N0}  (+{1})", baseVal, HeroInfoDatabase.FormatGrowPerLv(growVal, _evolvePlus)),
                Font = new Font("Segoe UI", 9f, FontStyle.Bold),
                ForeColor = UiTheme.TextMain,
                Location = new Point(8, 20),
                Width = w - 12,
                Height = 20
            };
            tile.Controls.AddRange(new Control[] { bar, lName, lVal });
            parent.Controls.Add(tile);
        }

        private int AddSectionTitle(int y, int w, string title)
        {
            Label lbl = new Label
            {
                Text = title,
                Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
                ForeColor = UiTheme.TextMuted,
                Location = new Point(4, y),
                Width = w - 8,
                Height = 20,
                UseMnemonic = false
            };
            _content.Controls.Add(lbl);
            return y + 22;
        }

        private static Panel CreateSectionCard(int y, int w, Color bg, Color border)
        {
            Panel p = new Panel
            {
                Location = new Point(0, y),
                Width = w,
                Height = 40,
                BackColor = bg
            };
            p.Paint += delegate(object s, PaintEventArgs e)
            {
                using (Pen pen = new Pen(border, 1f))
                {
                    e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
                }
            };
            return p;
        }

        private static int AddWrappedLabel(Panel parent, string text, Font font, Color color, int x, int y, int width)
        {
            if (width < 40) width = 40;
            Size measured = TextRenderer.MeasureText(
                text ?? "",
                font,
                new Size(width, int.MaxValue),
                TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPrefix);
            int h = Math.Max(16, measured.Height + 2);
            Label lbl = new Label
            {
                Text = text ?? "",
                Font = font,
                ForeColor = color,
                Location = new Point(x, y),
                Size = new Size(width, h),
                BackColor = Color.Transparent,
                UseMnemonic = false
            };
            parent.Controls.Add(lbl);
            return y + h;
        }

        private static Label MakePill(string text, Color bg, Color fg)
        {
            Font f = new Font("Segoe UI", 7.75f, FontStyle.Bold);
            Size sz = TextRenderer.MeasureText(text ?? "", f, new Size(400, 30), TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
            return new Label
            {
                Text = text ?? "",
                Font = f,
                BackColor = bg,
                ForeColor = fg,
                TextAlign = ContentAlignment.MiddleCenter,
                Size = new Size(sz.Width + 12, 20),
                Margin = new Padding(0, 0, 5, 4),
                UseMnemonic = false
            };
        }

        private static string FormatPermille(int permille)
        {
            if (permille % 10 == 0) return (permille / 10) + "%";
            return (permille / 10.0).ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + "%";
        }

        private static Color StarBg(int star)
        {
            if (star >= 8) return Color.FromArgb(254, 226, 226);
            if (star == 7) return UiTheme.WarnSoftBg;
            if (star == 6) return Color.FromArgb(243, 232, 255);
            if (star == 5) return UiTheme.PrimarySoftBg;
            return UiTheme.SoftBg;
        }

        private static Color StarFg(int star)
        {
            if (star >= 8) return Color.FromArgb(185, 28, 28);
            if (star == 7) return UiTheme.WarnSoftFg;
            if (star == 6) return Color.FromArgb(126, 34, 206);
            if (star == 5) return UiTheme.PrimarySoftFg;
            return UiTheme.TextMain;
        }

        private static Color CareerBg(int career)
        {
            switch (career)
            {
                case 1: return Color.FromArgb(254, 226, 226);
                case 2: return Color.FromArgb(243, 232, 255);
                case 3: return UiTheme.PrimarySoftBg;
                case 4: return UiTheme.SuccessSoftBg;
                default: return UiTheme.SoftBg;
            }
        }

        private static Color CareerFg(int career)
        {
            switch (career)
            {
                case 1: return Color.FromArgb(185, 28, 28);
                case 2: return Color.FromArgb(126, 34, 206);
                case 3: return UiTheme.PrimarySoftFg;
                case 4: return UiTheme.SuccessSoftFg;
                default: return UiTheme.TextMain;
            }
        }
    }

    public class HeroInfoDialog : Form
    {
        public HeroInfoDialog(HeroFullInfo hero, Image previewCard, Icon appIcon)
        {
            if (appIcon != null) Icon = appIcon;
            Text = string.Format("{0} ({1}★) — {2}",
                hero.Name,
                hero.Star,
                L10n.T("Thông Tin Tướng Chi Tiết", "Full Hero Information"));
            Size = new Size(960, 680);
            MinimumSize = new Size(760, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = UiTheme.AppBg;
            Font = new Font("Segoe UI", 9.5f);

            Panel root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                BackColor = UiTheme.AppBg
            };

            // Left: Live Hero Card + Copy Action
            CardPanel leftCard = new CardPanel
            {
                Dock = DockStyle.Left,
                Width = 290,
                Padding = new Padding(12)
            };
            Panel leftInner = new Panel { Dock = DockStyle.Fill, BackColor = Color.White };

            CardPanel imgWrap = new CardPanel
            {
                Dock = DockStyle.Fill,
                FillColor = UiTheme.PreviewNavy,
                BorderColor = Color.FromArgb(30, 41, 59),
                CornerRadius = 12,
                Padding = new Padding(6)
            };
            PictureBox pic = new PictureBox
            {
                Dock = DockStyle.Fill,
                BackColor = UiTheme.PreviewNavy,
                SizeMode = PictureBoxSizeMode.Zoom
            };
            if (previewCard != null)
            {
                pic.Image = new Bitmap(previewCard);
            }
            imgWrap.Controls.Add(pic);

            Panel btnBar = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 46,
                Padding = new Padding(0, 10, 0, 0),
                BackColor = Color.White
            };
            ModernButton btnCopy = new ModernButton
            {
                Text = L10n.T("Sao chép thông tin", "Copy Hero Info"),
                Kind = ModernButtonKind.Primary,
                Dock = DockStyle.Fill
            };
            HeroInfoPanel infoPanel = new HeroInfoPanel { Dock = DockStyle.Fill };
            infoPanel.SetHero(hero);
            btnCopy.Click += delegate
            {
                try
                {
                    Clipboard.SetText(hero.FormatPlainText(infoPanel.EvolvePlus));
                    btnCopy.Text = L10n.T("Đã sao chép!", "Copied!");
                }
                catch { }
            };
            btnBar.Controls.Add(btnCopy);

            leftInner.Controls.Add(imgWrap);
            leftInner.Controls.Add(btnBar);
            leftCard.Controls.Add(leftInner);

            // Right: Full Hero Info scrollable view
            Panel rightWrap = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 0, 0, 0),
                BackColor = UiTheme.AppBg
            };
            CardPanel rightCard = new CardPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14)
            };
            rightCard.Controls.Add(infoPanel);
            rightWrap.Controls.Add(rightCard);

            root.Controls.Add(rightWrap);
            root.Controls.Add(leftCard);
            Controls.Add(root);

            FormClosed += delegate
            {
                if (pic.Image != null)
                {
                    Image old = pic.Image;
                    pic.Image = null;
                    old.Dispose();
                }
            };
        }
    }
}
