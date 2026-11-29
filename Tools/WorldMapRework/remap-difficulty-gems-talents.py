# -*- coding: utf-8 -*-
import io


def edit(path, subs):
    s = io.open(path, encoding='utf-8').read()
    for a, b in subs:
        assert a in s, (path, a[:70])
        s = s.replace(a, b)
    io.open(path, 'w', encoding='utf-8').write(s)


E = 'G:/demos/gxdl/Assets/Editor/'

edit(E + 'DifficultyPrefabSource.cs', [
 ('builder.ImageNode("Difficulty Header", "Difficulty Portal", 633f, 8f, 100f, 100f,\n                new Color(0.10f, 0.30f, 0.28f, 0.8f)).raycastTarget = false;',
  'builder.ImageNode("Difficulty Header", "Difficulty Portal", 608f, 8f, 100f, 100f,\n                new Color(0.10f, 0.30f, 0.28f, 0.8f)).raycastTarget = false;'),
 ('var name = builder.TextNode("Difficulty Header", "Difficulty Name", 193f, 19f, 400f, 63f',
  'var name = builder.TextNode("Difficulty Header", "Difficulty Name", 178f, 19f, 400f, 63f'),
 ('var attempts = builder.TextNode("Difficulty Header", "Difficulty Attempts", 60f, 95f, 630f, 34f',
  'var attempts = builder.TextNode("Difficulty Header", "Difficulty Attempts", 45f, 95f, 630f, 34f'),
 ('builder.TextNode("Difficulty Header", "Difficulty Hint", 40f, 137f, 420f, 30f',
  'builder.TextNode("Difficulty Header", "Difficulty Hint", 25f, 137f, 420f, 30f'),
 ('var paper = builder.ImageNode("Difficulty Selection Detail", "Detail Paper", 16f, 0f, 718f, DetailHeight',
  'var paper = builder.ImageNode("Difficulty Selection Detail", "Detail Paper", 11f, 0f, 698f, DetailHeight'),
 ('var strip = builder.ImageNode("Difficulty Selection Detail", "Title Strip", 170f, 0f, 410f, 58f, Cream);',
  'var strip = builder.ImageNode("Difficulty Selection Detail", "Title Strip", 155f, 0f, 410f, 58f, Cream);'),
 ('var rewardState = builder.TextNode("Difficulty Selection Detail", "Reward State", 60f, 62f, 630f, 36f',
  'var rewardState = builder.TextNode("Difficulty Selection Detail", "Reward State", 45f, 62f, 630f, 36f'),
])

edit(E + 'GemsPrefabSource.cs', [
 ('builder.TextNode("", "Title", 203f, 17f, 340f, 63f,', 'builder.TextNode("", "Title", 188f, 17f, 340f, 63f,'),
 ('builder.TextNode("", "Gem Total Inventory", 540f, 29f, 196f, 44f',
  'builder.TextNode("", "Gem Total Inventory", 509f, 29f, 196f, 44f'),
 ('builder.TextNode("", "Gem Hint", 140f, 84f, 490f, 32f', 'builder.TextNode("", "Gem Hint", 125f, 84f, 490f, 32f'),
])

edit(E + 'TalentsPrefabSource.cs', [
 ('var tabs = builder.Node("", "Talent Branches", 27f, 160f, 750f, 52f);',
  'var tabs = builder.Node("", "Talent Branches", 22f, 160f, 720f, 52f);'),
 ('var content = builder.Node("Talent Constellation", "Map Content", 0f, 0f, 750f, 669f);',
  'var content = builder.Node("Talent Constellation", "Map Content", 0f, 0f, 720f, 669f);'),
 ('new Vector2(750f, 669f), Vector2.zero);', 'new Vector2(720f, 669f), Vector2.zero);'),
 ('builder.Node("Talent Constellation/Map Content", "Branch " + branch,\n                    branch * 750f, 0f, 750f, 669f);',
  'builder.Node("Talent Constellation/Map Content", "Branch " + branch,\n                    branch * 720f, 0f, 720f, 669f);'),
 ('            var point = NodePoints[index];\n',
  '            var point = NodePoints[index];\n            point.x -= 15f; // 720 宽口径：星座点整体左移保持居中\n'),
])
print('difficulty/gems/talents ok')
