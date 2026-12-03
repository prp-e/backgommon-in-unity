using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed class BackgammonGame : MonoBehaviour
{
    BackgammonRules board = new BackgammonRules();
    readonly List<int> dice = new List<int>();
    List<BackgammonRules.Move> legal = new List<BackgammonRules.Move>();
    readonly int[] score = new int[2];
    readonly int[] faces = new int[2];
    Texture2D boardArt, checkerArt, dieArt, triangles, circle, ring;
    GUIStyle title, label, button, small, caption, center, action;
    int player, selected = -1, winner = -1, cube = 1, owner = -1;
    const int Computer = 1;
    bool opening = true, rolled, busy, offer;
    bool solo = true, openingTurn;
    float computerAt;
    bool ComputerTurn => solo && !opening && player == Computer;
    bool CanDouble => !opening && !rolled && !openingTurn && cube < 64 && (owner < 0 || owner == player);
    string result;
    Color ivory = new Color32(246, 232, 199, 255);
    Color gold = new Color32(218, 179, 105, 255);
    readonly Color ink = new Color32(15, 23, 21, 255);
    readonly Color panel = new Color32(28, 40, 35, 255);
    readonly Color edge = new Color32(76, 80, 59, 255);
    readonly Color muted = new Color32(179, 187, 162, 255);
    bool artworkReady;
    float moveTimeLeft;
    Vector2 travelFrom, travelTo, hitFrom, hitTo;
    int moving = -1, hiddenPoint = -1;
    bool hit;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        if (FindFirstObjectByType<BackgammonGame>() == null)
            new GameObject("Backgammon").AddComponent<BackgammonGame>();
        if (Camera.main == null)
        {
            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.AddComponent<Camera>().clearFlags = CameraClearFlags.SolidColor;
        }
    }

    void Awake()
    {
        boardArt = Resources.Load<Texture2D>("Board");
        checkerArt = Resources.Load<Texture2D>("Checkers");
        dieArt = Resources.Load<Texture2D>("Die");
        artworkReady = boardArt != null && checkerArt != null && dieArt != null;
        if (!artworkReady)
            Debug.LogError("Backgammon requires the Board, Checkers, and Die textures under Assets/Resources.");
        circle = Disc(false);
        ring = Disc(true);
        triangles = new Texture2D(64, 128, TextureFormat.RGBA32, false);
        triangles.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < 128; y++)
        {
            float halfWidth = 31.5f * y / 127f;
            for (int x = 0; x < 64; x++)
                triangles.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(halfWidth - Mathf.Abs(x - 31.5f) + .5f)));
        }
        triangles.Apply();
    }

    Texture2D Disc(bool outline)
    {
        const int size = 64;
        var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            float radius = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f));
            float alpha = Mathf.Clamp01(31.5f - radius);
            if (outline)
                alpha *= Mathf.Clamp01(radius - 28.5f);
            texture.SetPixel(x, y, new Color(1, 1, 1, alpha));
        }
        texture.Apply();
        return texture;
    }

    void Update()
    {
        moveTimeLeft = Mathf.MoveTowards(moveTimeLeft, 0, Time.unscaledDeltaTime / .32f);
        if (!ComputerTurn || busy || moveTimeLeft > 0 || winner >= 0 || offer || Time.unscaledTime < computerAt)
            return;

        if (!rolled)
        {
            if (CanDouble && PipCount(0) - PipCount(Computer) >= 28 && PipCount(Computer) < 70)
                offer = true;
            else
                StartCoroutine(Roll());
        }
        else if (legal.Count == 0)
            EndTurn();
        else
            PlayMove(ChooseComputerMove());
    }

    void ResetGame()
    {
        board = new BackgammonRules();
        dice.Clear();
        legal.Clear();
        faces[0] = faces[1] = 0;
        selected = winner = owner = -1;
        cube = 1;
        opening = true;
        rolled = offer = openingTurn = false;
    }

    string Name(int side) => solo ? (side == 0 ? "You" : "Computer") : (side == 0 ? "Ivory" : "Mahogany");

    int PipCount(int side)
    {
        int total = board.OnBar[side] * 25;
        for (int relative = 0; relative < 24; relative++)
            total += Count(BackgammonRules.Point(side, relative), side) * (relative + 1);
        return total;
    }

    BackgammonRules.Move ChooseComputerMove()
    {
        var best = legal[0];
        int bestValue = int.MinValue;
        foreach (var move in legal)
        {
            int value = move.Die;
            if (move.To == BackgammonRules.Off)
                value += 30;
            else if (Count(move.To, 0) == 1)
                value += 20;
            else if (Count(move.To, Computer) == 1)
                value += 12;
            if (move.From != BackgammonRules.Bar && Count(move.From, Computer) == 2)
                value -= 8;
            if (value <= bestValue)
                continue;
            best = move;
            bestValue = value;
        }
        return best;
    }

    void AcceptDouble()
    {
        cube *= 2;
        owner = 1 - player;
        offer = false;
        computerAt = Time.unscaledTime + .45f;
    }

    void OfferDouble()
    {
        if (!solo)
            offer = true;
        else if (PipCount(Computer) - PipCount(player) > 40 && PipCount(player) < 65)
            Finish(player, cube, "Double declined");
        else
            AcceptDouble();
    }

    IEnumerator Roll()
    {
        busy = true;
        for (int i = 0; i < 10; i++)
        {
            faces[0] = Random.Range(1, 7);
            faces[1] = Random.Range(1, 7);
            yield return new WaitForSecondsRealtime(.035f + i * .006f);
        }
        busy = false;
        if (opening)
        {
            int starter = BackgammonRules.OpeningWinner(faces[0], faces[1]);
            if (starter < 0)
                yield break;
            player = starter;
            opening = false;
            openingTurn = true;
        }
        computerAt = Time.unscaledTime + (openingTurn ? 1.65f : .45f);
        rolled = true;
        dice.AddRange(faces);
        if (faces[0] == faces[1])
            dice.AddRange(faces);
        RefreshMoves();
    }

    void RefreshMoves()
    {
        legal = board.LegalMoves(player, dice);
        selected = legal.Exists(move => move.From == BackgammonRules.Bar) ? BackgammonRules.Bar : -1;
    }

    void EndTurn()
    {
        rolled = false;
        player = 1 - player;
        openingTurn = false;
        computerAt = Time.unscaledTime + .55f;
        dice.Clear();
        legal.Clear();
        selected = -1;
        faces[0] = faces[1] = 0;
    }

    void Finish(int side, int value, string kind)
    {
        winner = side;
        score[side] += value;
        result = Name(side) + " wins · " + kind + " · +" + value;
    }

    int Count(int point, int side)
    {
        if (point == BackgammonRules.Bar)
            return board.OnBar[side];
        if (point == BackgammonRules.Off)
            return board.BorneOff[side];
        return Mathf.Max(0, board.Points[point] * BackgammonRules.Sign(side));
    }

    void SelectPoint(int point)
    {
        foreach (var move in legal)
        {
            if (move.From != selected || move.To != point)
                continue;
            PlayMove(move);
            return;
        }
        selected = legal.Exists(move => move.From == point) ? point : -1;
    }

    void PlayMove(BackgammonRules.Move move)
    {
        moving = player;
        hiddenPoint = move.To;
        travelFrom = Slot(move.From, player, Count(move.From, player) - 1);
        hit = move.To < 24 && Count(move.To, 1 - player) == 1;
        if (hit)
            hitFrom = Slot(move.To, 1 - player, 0);
        board.Apply(player, move);
        travelTo = Slot(move.To, player, Count(move.To, player) - 1);
        if (hit)
            hitTo = Slot(BackgammonRules.Bar, 1 - player, Count(BackgammonRules.Bar, 1 - player) - 1);
        moveTimeLeft = 1;
        computerAt = Time.unscaledTime + .65f;
        dice.Remove(move.Die);
        RefreshMoves();
        if (board.BorneOff[player] == 15)
        {
            int multiplier = board.WinMultiplier(player);
            Finish(player, cube * multiplier, multiplier == 3 ? "Backgammon" : multiplier == 2 ? "Gammon" : "Single");
        }
    }

    Rect PointRect(int point)
    {
        bool top = point >= 12;
        int column = top ? point - 12 : 11 - point;
        return new Rect(119 + column * 49 + (column >= 6 ? 52 : 0), top ? 151 : 404, 48, 208);
    }

    Vector2 Slot(int point, int side, int index)
    {
        if (point == BackgammonRules.Off)
            return new Vector2(882, side == 0 ? 585 - index * 10 : 179 + index * 10);
        if (point == BackgammonRules.Bar)
            return new Vector2(439, side == 0 ? 418 + index * 11 : 346 - index * 11);
        var rect = PointRect(point);
        int step = Mathf.Min(40, 170 / Mathf.Max(4, Count(point, side) - 1));
        return new Vector2(rect.center.x, point >= 12 ? rect.y + 24 + index * step : rect.yMax - 24 - index * step);
    }

    void Fill(Rect rect, Color color, Texture texture = null)
    {
        GUI.color = color;
        GUI.DrawTexture(rect, texture == null ? Texture2D.whiteTexture : texture);
        GUI.color = Color.white;
    }

    void Checker(Vector2 center, int side, float size = 43)
    {
        Fill(new Rect(center.x - size / 2 + 1, center.y - size / 2 + 3, size, size),
            new Color(0, 0, 0, .46f), circle);
        var rect = new Rect(center.x - size / 2, center.y - size / 2, size, size);
        GUI.DrawTextureWithTexCoords(rect, checkerArt, new Rect(side * .5f, 0, .5f, 1));
    }

    void Stack(int point, int side)
    {
        int count = Count(point, side);
        bool inFlight = moveTimeLeft > 0 && ((point == hiddenPoint && side == moving) ||
            (hit && point == BackgammonRules.Bar && side == 1 - moving));
        for (int i = 0; i < count - (inFlight ? 1 : 0); i++)
            Checker(Slot(point, side, i), side, point == BackgammonRules.Off ? 33 : 43);
    }

    void Die(Vector2 position, int value, bool dim = false)
    {
        if (value == 0)
            return;
        Matrix4x4 before = GUI.matrix;
        float phase = Time.unscaledTime * 27 + position.x * .09f;
        Vector2 center = position;
        if (busy)
        {
            center.y -= Mathf.Abs(Mathf.Sin(phase)) * 12;
            GUIUtility.RotateAroundPivot(Mathf.Sin(phase) * 24, center);
        }
        var shade = new Color(1, 1, 1, dim ? .35f : 1f);
        Fill(new Rect(center.x - 22, center.y - 19, 44, 44), new Color(0, 0, 0, .4f), dieArt);
        Fill(new Rect(center.x - 22, center.y - 22, 44, 44), shade, dieArt);
        for (int y = -1; y <= 1; y++)
        for (int x = -1; x <= 1; x++)
        {
            bool pip = x == 0 && y == 0 && value % 2 == 1 ||
                x == y && x != 0 && value >= 2 ||
                x == -y && x != 0 && value >= 4 ||
                y == 0 && x != 0 && value == 6;
            if (pip)
                Fill(new Rect(center.x + x * 10 - 3, center.y + y * 10 - 3, 6, 6), new Color(ink.r, ink.g, ink.b, shade.a), circle);
        }
        GUI.matrix = before;
    }

    GUIStyle Style(GUIStyle basis, int size, Color color, TextAnchor align)
    {
        var style = new GUIStyle(basis) { fontSize = size, alignment = align };
        style.normal.textColor = color;
        return style;
    }

    void ScoreCard(Rect bounds, int side)
    {
        bool active = !opening && (winner == side || (winner < 0 && player == side));
        Fill(bounds, active ? gold : edge);
        Fill(new Rect(bounds.x + 1, bounds.y + 1, bounds.width - 2, bounds.height - 2), panel);
        Checker(new Vector2(bounds.x + 23, bounds.center.y), side, 26);
        GUI.Label(new Rect(bounds.x + 43, bounds.y, bounds.width - 74, bounds.height), Name(side), caption);
        GUI.Label(new Rect(bounds.xMax - 38, bounds.y, 31, bounds.height), score[side].ToString(), center);
    }

    bool Control(float x, string text, bool primary = false)
    {
        var rect = new Rect(x, 655, 166, 42);
        bool hovered = rect.Contains(Event.current.mousePosition);
        Fill(rect, primary || hovered ? gold : edge);
        Fill(new Rect(x + 1, 656, 164, 40), primary ? (hovered ? ivory : gold) : panel);
        return GUI.Button(rect, text, primary ? action : button);
    }

    void MarkSelection(int point, bool canMove)
    {
        int count = Count(point, player);
        if (!canMove || count == 0 || !legal.Exists(move => move.From == point))
            return;
        bool current = selected == point;
        Vector2 top = Slot(point, player, count - 1);
        float radius = current ? 24 : 21;
        if (current)
            radius += Mathf.Sin(Time.unscaledTime * 5) * 1.5f;
        Fill(new Rect(top.x - radius, top.y - radius, radius * 2, radius * 2),
            current ? gold : new Color(gold.r, gold.g, gold.b, .58f), ring);
    }

    Rect Tray(int side) => new Rect(850, side == 0 ? 407 : 151, 64, 207);

    Rect BarSlot(int side) => new Rect(418, side == 0 ? 399 : 156, 42, 211);

    void DrawPoint(Rect rect, int point, Color tint)
    {
        bool top = point >= 12;
        GUI.color = tint;
        GUI.DrawTextureWithTexCoords(rect, triangles, new Rect(0, top ? 0 : 1, 1, top ? 1 : -1));
        GUI.color = Color.white;
    }

    void OnGUI()
    {
        if (title == null)
        {
            title = Style(GUI.skin.label, 42, ivory, TextAnchor.MiddleLeft);
            title.fontStyle = FontStyle.Bold;
            label = Style(GUI.skin.label, 18, ivory, TextAnchor.MiddleLeft);
            caption = Style(GUI.skin.label, 14, muted, TextAnchor.MiddleLeft);
            small = Style(GUI.skin.label, 13, ivory, TextAnchor.MiddleCenter);
            center = Style(GUI.skin.label, 21, ivory, TextAnchor.MiddleCenter);
            button = Style(GUI.skin.label, 16, ivory, TextAnchor.MiddleCenter);
            button.fontStyle = FontStyle.Bold;
            button.hover.textColor = ivory;
            button.active.textColor = gold;
            action = new GUIStyle(button);
            action.normal.textColor = action.hover.textColor = action.active.textColor = ink;
        }

        Fill(new Rect(0, 0, Screen.width, Screen.height), ink);
        float scale = Mathf.Min(Screen.width / 960f, Screen.height / 720f);
        GUI.matrix = Matrix4x4.TRS(new Vector3((Screen.width - 960 * scale) / 2, (Screen.height - 720 * scale) / 2, 0),
            Quaternion.identity, new Vector3(scale, scale, 1));
        GUI.Label(new Rect(42, 14, 470, 63), "Backgammon", title);
        if (!artworkReady)
        {
            GUI.Label(new Rect(43, 82, 850, 34), "Artwork failed to load. Reimport the three textures in Assets/Resources.", label);
            return;
        }
        ScoreCard(new Rect(577, 27, 162, 46), 0);
        ScoreCard(new Rect(751, 27, 166, 46), 1);
        string status = winner >= 0 ? result : offer ? Name(1 - player) + ", accept the double?" :
            busy ? "Rolling…" : opening ? (faces[0] > 0 ? "Opening tie · roll again" : "Opening roll · one die per side") :
            openingTurn && dice.Count == 2 ? Name(player) + (player == 0 && solo ? " start" : " starts") + " · lower opening roll" :
            ComputerTurn ? "Computer turn" :
            Name(player) + (rolled ? (legal.Count == 0 ?
                (dice.Count == 0 ? " · turn complete" : " · no legal moves") : " · " + dice.Count + " moves remaining") : " to roll");
        GUI.Label(new Rect(43, 76, 550, 32), status, label);
        GUI.Label(new Rect(738, 76, 184, 32), $"Cube {cube} · {(owner < 0 ? "Centered" : Name(owner))}", small);
        Fill(new Rect(41, 126, 795, 526), new Color(0, 0, 0, .38f));
        Fill(new Rect(42, 117, 793, 528), Color.white, boardArt);
        bool canMove = rolled && moveTimeLeft <= 0 && winner < 0 && !ComputerTurn;
        for (int point = 0; point < 24; point++)
        {
            Rect rect = PointRect(point);
            DrawPoint(rect, point, point % 2 == 0 ? new Color32(212, 171, 108, 222) : new Color32(115, 55, 43, 235));
            int index = point;
            bool target = canMove && legal.Exists(move => move.From == selected && move.To == index);
            if (target)
            {
                DrawPoint(rect, point, new Color32(244, 215, 136, 155));
                var marker = new Vector2(rect.center.x, point >= 12 ? rect.yMax - 23 : rect.y + 23);
                Fill(new Rect(marker.x - 6, marker.y - 6, 12, 12), ivory, circle);
            }
            GUI.Label(new Rect(rect.x, point >= 12 ? 130 : 617, rect.width, 22), (point + 1).ToString(), small);
            Stack(point, 0);
            Stack(point, 1);
            MarkSelection(point, canMove);
        }

        for (int side = 0; side < 2; side++)
        {
            Rect tray = Tray(side);
            bool selectable = side == player && canMove && legal.Exists(move => move.From == selected && move.To == BackgammonRules.Off);
            Fill(tray, selectable ? gold : edge);
            Fill(new Rect(tray.x + 1, tray.y + 1, tray.width - 2, tray.height - 2), panel);
            GUI.Label(new Rect(tray.x - 1, tray.y - 23, tray.width + 2, 22), $"Off {board.BorneOff[side]}/15", small);
            Stack(BackgammonRules.Bar, side);
            Stack(BackgammonRules.Off, side);
        }
        MarkSelection(BackgammonRules.Bar, canMove);

        if (faces[0] > 0)
        {
            bool firstUsed = rolled && !dice.Contains(faces[0]);
            bool secondUsed = rolled && !dice.Contains(faces[1]);
            Die(new Vector2(247, 381), faces[0], firstUsed);
            Die(new Vector2(302, 381), faces[1], secondUsed);
            if (opening || openingTurn)
            {
                GUI.Label(new Rect(219, 345, 56, 14), Name(0), small);
                GUI.Label(new Rect(274, 345, 56, 14), Name(1), small);
            }
            if (rolled && faces[0] == faces[1])
                GUI.Label(new Rect(326, 365, 61, 32), $"×{dice.Count}", small);
        }
        if (moveTimeLeft > 0)
        {
            float t = Mathf.SmoothStep(0, 1, 1 - moveTimeLeft);
            Vector2 lift = Vector2.up * (Mathf.Sin(t * Mathf.PI) * 35);
            Checker(Vector2.Lerp(travelFrom, travelTo, t) - lift, moving);
            if (hit)
                Checker(Vector2.Lerp(hitFrom, hitTo, t) - lift, 1 - moving);
        }

        if (winner >= 0)
        {
            if (Control(42, "Next game", true))
                ResetGame();
            return;
        }
        if (offer)
        {
            if (Control(42, "Accept double", true))
                AcceptDouble();
            if (Control(219, "Concede game"))
                Finish(player, cube, "Double declined");
            return;
        }

        if (!busy && !rolled && !ComputerTurn)
        {
            if (Control(42, opening ? "Starter roll" : "Roll dice", true))
                StartCoroutine(Roll());
            if (opening && faces[0] == 0 && score[0] == 0 && score[1] == 0 &&
                Control(219, solo ? "Two players" : "Vs computer"))
                solo = !solo;
            if (CanDouble && Control(219, "Offer double"))
                OfferDouble();
        }

        if (rolled && moveTimeLeft <= 0)
        {
            if (legal.Count == 0 && Control(42, "End turn", true))
                EndTurn();
            for (int point = 0; point < 26; point++)
            {
                int index = point;
                bool source = legal.Exists(move => move.From == index);
                bool target = legal.Exists(move => move.From == selected && move.To == index);
                if (!source && !target)
                    continue;
                Rect rect = point < 24 ? PointRect(point) : point == 24 ?
                    BarSlot(player) : Tray(player);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none))
                    SelectPoint(point);
            }
        }
        string hint = opening ? "The higher die determines who goes first." :
            !rolled || legal.Count == 0 ? "" : selected < 0 ? "Select a ringed checker." : "Choose a highlighted point or the off tray.";
        GUI.Label(new Rect(495, 662, 422, 30), hint, caption);
    }
}
