using UnityEngine;
using UnityEngine.InputSystem;

namespace ForestGunPrototype
{
    // UI V01 presentation. Gameplay, input and saved progress remain owned by their existing systems.
    public sealed partial class PrototypeUI
    {
        Font headingFont, numericFont;
        Texture2D hudFade;
        GUIStyle hudText, rightSmall, rightNumber;
        int gallerySelection = -1;
        static readonly string[] GalleryHints = {
            "발톱이 스친 숲길", "포자가 흩날리는 길", "등불 주위를 맴도는 그림자", "숲의 가장 깊은 곳",
            "낮게 뒤엉킨 가시", "발아래 이어진 어둠", "머리 위 무거운 소리", "발목에 깔리는 안개",
            "같은 길을 오가는 날", "발판 너머의 틈", "천장 아래 남은 흔적"
        };

        void Surface(Rect bounds)
        {
            Box(bounds, Ink);
            Frame(bounds, PrototypeTheme.Line);
        }

        void Keycap(Rect bounds, string key, bool pressed = false)
        {
            Box(new Rect(bounds.x, bounds.y + 3, bounds.width, bounds.height), PrototypeTheme.Line);
            if (pressed) bounds.y += 2;
            Box(bounds, pressed ? Gold : PrototypeTheme.Surface);
            Frame(bounds, pressed ? Gold : PrototypeTheme.Line);
            var old = small.normal.textColor;
            small.normal.textColor = pressed ? Ink : Paper;
            Label(bounds.x, bounds.y - 1, bounds.width, bounds.height, key, small, true);
            small.normal.textColor = old;
        }

        void HudBackdrop(Rect bounds, bool right)
        {
            GUI.DrawTextureWithTexCoords(bounds, hudFade, new Rect(right ? 1 : 0, 0, right ? -1 : 1, 1));
        }

        void Hud()
        {
            var p = G.Player;
            if (p == null) return;
            float ui = Mathf.Clamp(PrototypeSave.Settings.uiScale, .8f, 1.4f);
            var matrix = GUI.matrix;
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(36, 684, 0), Quaternion.identity, new Vector3(ui, ui, 1));
            HudBackdrop(new Rect(-12, -106, 330, 110), false);
            Label(0, -100, 99, 58, Mathf.CeilToInt(p.Health).ToString(), number);
            Label(104, -74, 75, 24, "/ " + PrototypePlayer.MaxHealth.ToString("0"), small);
            Label(252, -74, 42, 25, "체력", hudText);
            Box(new Rect(0, -40, 288, 8), PrototypeTheme.Line);
            Box(new Rect(0, -40, 288 * Mathf.Clamp01(p.HealthNormalized), 8), p.Health <= 30 ? PrototypeTheme.Danger : PrototypeTheme.Recovery);
            Box(new Rect(288 * .3f, -44, 2, 16), Paper);
            Label(0, -23, 290, 23, "│ 자동 회복 한계 30", small);
            GUI.matrix = matrix * Matrix4x4.TRS(new Vector3(1244, 684, 0), Quaternion.identity, new Vector3(ui, ui, 1));
            HudBackdrop(new Rect(-330, -112, 342, 116), true);
            Art(new Rect(-302, -108, 68, 35), PrototypeTheme.WeaponIcon(p.ActiveWeapon), Color.white);
            string model = p.Melee ? "" : " Mk." + PrototypeSave.Data.models[p.ActiveWeapon];
            Label(-224, -102, 224, 35, p.ActiveWeaponName + model, hudText);
            if (!p.Melee)
            {
                GUI.Label(new Rect(-195, -73, 112, 60), p.ActiveAmmo.ToString("00"), rightNumber);
                Label(-75, -44, 75, 25, "/ " + p.ActiveReserve, small);
                if (p.Reloading)
                {
                    GUI.Label(new Rect(-210, -21, 210, 23), "재장전 중…", rightSmall);
                    Box(new Rect(-302, 5, 302, 3), PrototypeTheme.Line);
                    Box(new Rect(-302, 5, 302 * Mathf.Clamp01(p.ReloadProgress), 3), Gold);
                }
                else
                {
                    string key = PrototypeInput.Label(GameAction.Reload);
                    float kw = Mathf.Max(30, small.CalcSize(new GUIContent(key)).x + 16);
                    Keycap(new Rect(-76 - kw, -22, kw, 22), key);
                    Label(-66, -22, 66, 25, "재장전", small);
                }
            }
            else GUI.Label(new Rect(-265, -36, 265, 30), "좌클릭 유지 · 근접 공격", rightSmall);
            GUI.matrix = matrix;

            if (!G.BossArena)
            {
                GUI.Label(new Rect(910, 30, 334, 27), G.AreaName, rightSmall);
                GUI.Label(new Rect(910, 58, 334, 23), G.RoomLocked ? "봉쇄 전투 · 남은 적 " + G.ArenaEnemiesRemaining : "STAGE 00", rightSmall);
            }
            if (G.BossArena && G.Boss != null && G.Boss.IsAlive)
            {
                Label(380, 29, 520, 34, "숲의 수호자", hudText, true);
                Box(new Rect(385, 69, 510, 6), PrototypeTheme.Surface);
                Box(new Rect(385, 69, 510 * G.Boss.HealthNormalized, 6), PrototypeTheme.Danger);
            }
            if (G.Mode == GameMode.Playing)
            {
                var interaction = G.Nearest;
                if (interaction != null)
                {
                    Vector2 pos = WorldPoint(interaction.transform.position + Vector3.up * 1.1f);
                    string key = PrototypeInput.Label(GameAction.Interact), action = interaction.DisplayName;
                    float kw = Mathf.Max(28, small.CalcSize(new GUIContent(key)).x + 14);
                    float width = Mathf.Clamp(hudText.CalcSize(new GUIContent(action)).x + kw + 40, 120, 420);
                    float x = Mathf.Clamp(pos.x - width / 2, 20, 1260 - width), y = Mathf.Clamp(pos.y - 45, 100, 530);
                    Surface(new Rect(x, y, width, 44));
                    Keycap(new Rect(x + 10, y + 9, kw, 23), key);
                    Label(x + kw + 21, y + 10, width - kw - 28, 27, action, hudText);
                }
                Tutorial();
            }
            foreach (var point in G.Effects.CriticalPoints)
            {
                Vector2 pos = WorldPoint(new Vector3(point.x, point.y, 0));
                Label(pos.x-80,pos.y-40,160,30,"약점 명중",new GUIStyle(small){normal={textColor=Gold}},true);
            }
            if (G.DamageFlash > 0) Box(new Rect(G.DamageDirection>0?0:1245,0,35,720),new Color(.9f,.17f,.12f,G.DamageFlash*PrototypeSave.Settings.flash));
        }

        void DrawReticle(PrototypePlayer player)
        {
            if (Mouse.current == null || Event.current.type != EventType.Repaint) return;

            Vector2 cursor = ScreenPoint(Mouse.current.position.ReadValue());
            var viewport = new Rect(0, 0, 1280, 720);
            if (!viewport.Contains(cursor)) return;

            float radius = 8 + player.Spread * 1.3f;
            GUI.BeginGroup(viewport);
            ReticleStroke(new Rect(cursor.x - radius - 5, cursor.y - 1, 5, 2));
            ReticleStroke(new Rect(cursor.x + radius, cursor.y - 1, 5, 2));
            ReticleStroke(new Rect(cursor.x - 1, cursor.y - radius - 5, 2, 5));
            ReticleStroke(new Rect(cursor.x - 1, cursor.y + radius, 2, 5));
            if (G.HitMarker > 0) Label(cursor.x - 12, cursor.y - 17, 24, 32, "×", text, true);
            GUI.EndGroup();
        }

        void ReticleStroke(Rect stroke)
        {
            Box(new Rect(stroke.x - 1, stroke.y - 1, stroke.width + 2, stroke.height + 2), Ink);
            Box(stroke, Paper);
        }

        void Struggle()
        {
            Vector2 pos = WorldPoint(G.Player.transform.position + Vector3.up * 2.1f);
            float x = Mathf.Clamp(pos.x - 150, 20, 960), y = Mathf.Clamp(pos.y - 95, 24, 460);
            var art = G.GetComponent<PrototypeSequenceArt>();
            if (G.Captor != null && (art.HasBrambleScene || G.Captor.Kind == EnemyKind.SporeShooter || G.Captor.Kind == EnemyKind.LanternMoth))
            {
                Box(new Rect(0, 0, 1280, 720), new Color(.075f,.10f,.13f,.95f));
                if (art.HasBrambleScene) art.DrawBrambleScene(G.ModeTime, 1, 1, true);
                else if (G.Captor.Kind == EnemyKind.LanternMoth)
                    LanternMothVisual.DrawScene(new Rect(0,0,1280,720), G.ModeTime, true);
                else art.DrawSporeStruggle(G.ModeTime, 1, 1);
                x = 490;
                y = 20;
                pos.x = 640;
            }
            Surface(new Rect(x, y, 300, 108));
            Label(x + 16, y + 13, 160, 25, "붙잡힘 · 탈출", hudText);
            var old = rightSmall.normal.textColor; rightSmall.normal.textColor = Gold;
            GUI.Label(new Rect(x + 165, y + 13, 119, 25), G.Gauge.Value + " / 100", rightSmall);
            rightSmall.normal.textColor = old;
            Box(new Rect(x + 16, y + 46, 268, 8), PrototypeTheme.Line);
            Box(new Rect(x + 16, y + 46, 268 * G.Gauge.Value / 100f, 8), Gold);
            bool pressed = PrototypeInput.Held(GameAction.Struggle) || Mathf.FloorToInt(G.ModeTime * 2) % 2 == 0;
            string key = PrototypeInput.Label(GameAction.Struggle);
            float kw = Mathf.Max(62, small.CalcSize(new GUIContent(key)).x + 18);
            float start = x + (300 - kw - 125) / 2;
            Keycap(new Rect(start, y + 70, kw, 23), key, pressed);
            Label(start + kw + 10, y + 71, 135, 26, "연타하여 탈출", small);
            Box(new Rect(Mathf.Clamp(pos.x - 4, x + 12, x + 280), y + 108, 8, 4), Gold);
        }

        void ArchiveHeading()
        {
            Box(new Rect(0, 0, 1280, 720), Ink);
            Label(58, 38, 800, 54, "숲의 기록", big);
            Label(60, 102, 780, 28, "스테이지 00 · 전령의 훈련 숲", small);
            int count = 0; foreach (string id in GalleryIds) if (PrototypeSave.Data.gallery.Contains(id)) count++;
            GUI.Label(new Rect(956, 102, 266, 25), "발견한 기록 " + count + " / " + GalleryIds.Length, rightSmall);
            Box(new Rect(58, 144, 1164, 1), PrototypeTheme.Line);
        }

        bool SceneChoice(float y, string name, bool selected)
        {
            bool hit = Button(934, y, 288, name);
            if (selected) { Frame(new Rect(934, y, 288, 45), Gold); Box(new Rect(934, y, 3, 45), Gold); }
            return hit;
        }

        void Defeat()
        {
            var art = G.GetComponent<PrototypeSequenceArt>();
            if (G.GalleryReplay)
            {
                ArchiveHeading();
                art.Draw(new Rect(58, 176, 828, 466));
                Frame(new Rect(58, 176, 828, 466), PrototypeTheme.Line);
                Label(80, 194, 710, 24, "FOREST ARCHIVE", small);
                if (!art.HasBrambleScene && !art.ShowsSporeDefeatIllustration) Label(80, 606, 750, 24, "임시 연출 · 최종 아트 제작 예정", small);
                Label(934, 180, 288, 26, "STAGE 00 / ARCHIVE", small);
                Label(934, 216, 288, 42, GalleryName(G.DefeatId), text);
                float y = 282;
                if (!G.DefeatId.Contains("trap")) { if (SceneChoice(y, "붙잡힘", G.ReplaySection == 0)) G.SelectReplay(0); y += 60; }
                if (SceneChoice(y, "패배", G.ReplaySection == 1)) G.SelectReplay(1); y += 60;
                if (SceneChoice(y, "일러스트", G.ReplaySection == 2)) G.SelectReplay(2); y += 60;
                if (G.ReplaySection == 2)
                {
                    if (Button(934, y, 138, "그림 1")) G.SelectIllustration(0);
                    if (Button(1084, y, 138, "그림 2")) G.SelectIllustration(1);
                    Frame(new Rect(G.DefeatPage == 0 ? 934 : 1084, y, 138, 45), Gold);
                }
                if (Button(58, 660, 260, "Esc · 목록으로")) G.FinishDefeat();
            }
            else
            {
                art.Draw(new Rect(0, 0, 1280, 720));
                Box(new Rect(0, 0, 1280, 115), new Color(Ink.r, Ink.g, Ink.b, .85f));
                Label(55,30,840,48,GalleryName(G.DefeatId),big);
                Label(58,83,800,25,art.HasBrambleScene?"FOREST ARCHIVE / 가시발톱":art.ShowsSporeDefeatIllustration?"FOREST ARCHIVE / 포자에 잠식된 전령":"FOREST ARCHIVE / 임시 연출 · 아트 미정",small);
                Surface(new Rect(345,635,590,52));
                Label(360,648,560,30,G.DefeatPage<0?"좌클릭 · 일러스트 보기     Esc · 체크포인트":G.DefeatPage==0?"좌클릭 · 다음 일러스트     Esc · 체크포인트":"좌클릭 · 체크포인트로 돌아가기",small,true);
            }
        }

        void GalleryThumbnail(Rect bounds, int index, bool unlocked)
        {
            Box(bounds, PrototypeTheme.Surface);
            // Neutral silhouettes for the existing temporary enemies/traps, never final character art.
            Color c = unlocked ? Muted : PrototypeTheme.Line;
            float cx = bounds.center.x, cy = bounds.center.y;
            if (index < 4)
            {
                Box(new Rect(cx-20,cy-15,40,30),c);
                Box(new Rect(cx-32,cy-21,12,14),c);Box(new Rect(cx+20,cy-21,12,14),c);
                if (index == 2) { Box(new Rect(cx-59,cy-9,33,17),c);Box(new Rect(cx+26,cy-9,33,17),c); }
            }
            else for (int i = 0; i < 4; i++) Box(new Rect(cx - 38 + i * 22, cy - 12 + i % 2 * 7, 8, 30 - i % 2 * 7), c);
        }

        void Gallery()
        {
            ArchiveHeading();
            int activate = -1;
            galleryScroll = GUI.BeginScrollView(new Rect(58,176,828,466),galleryScroll,new Rect(0,0,803,Mathf.CeilToInt(GalleryIds.Length/3f)*214));
            for (int i = 0; i < GalleryIds.Length; i++)
            {
                float x = i % 3 * 268, y = i / 3 * 214;
                bool open = PrototypeSave.Data.gallery.Contains(GalleryIds[i]);
                Rect card = new Rect(x, y, 250, 198);
                Box(card, PrototypeTheme.Surface); Frame(card, PrototypeTheme.Line);
                GalleryThumbnail(new Rect(x+12,y+12,226,101),i,open);
                Label(x+14,y+126,222,31,open?GalleryNames[i]:"미발견",hudText);
                Label(x+14,y+161,222,25,open?(i<4?"붙잡힘 · 패배 · 일러스트":"패배 · 일러스트"):GalleryHints[i],small);
                bool hover = card.Contains(Event.current.mousePosition);
                if (gallerySelection == i || (open && hover)) Frame(card, Gold);
                if (open)
                {
                    GUI.SetNextControlName("archive-"+i);
                    if (GUI.Button(card, GUIContent.none, GUIStyle.none)) { gallerySelection = i; activate = i; G.Audio.Play("tap", .5f); }
                    if (GUI.GetNameOfFocusedControl() == "archive-"+i) Frame(card, Paper);
                }
            }
            GUI.EndScrollView();
            Label(934,180,288,27,"STAGE 00 / ARCHIVE",small);
            Label(934,221,288,70,gallerySelection>=0?GalleryNames[gallerySelection]:"남겨진 숲의 흔적",text);
            Label(934,296,280,80,"발견한 기록을 선택하세요.\n장면을 바로 감상할 수 있습니다.",small);
            if (Button(58,660,260,"Esc · 돌아가기")) G.SetMode(G.ReturnMode);
            // Switching after EndScrollView keeps IMGUI's layout groups balanced.
            if (activate >= 0) G.ReplayGallery(GalleryIds[activate]);
        }
    }
}
