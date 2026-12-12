using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Wuyuan.Logic;

namespace Wuyuan.EditorTools
{
    /// <summary>
    /// 菜单：Wuyuan/Simulate Playthrough。不开界面，直接用游戏进度逻辑把五关按标准解通关一遍，
    /// 检查：证词逐段露出、发现组合、点亮、叙事和补给、存档往返、回改变暗和重新点亮、整块摆放不能翻转。
    /// 结果输出到 Console，并写入 项目根目录/Logs/WuyuanSim.txt。
    /// </summary>
    public static class SimulatePlaythroughMenu
    {
        [MenuItem("Wuyuan/Simulate Playthrough")]
        public static void Run()
        {
            var sb = new StringBuilder();
            int bad = 0;
            Action<bool, string> check = (c, msg) => { if (!c) { bad++; sb.AppendLine("  ✗ " + msg); } };

            LevelPack pack = DemoV4Pack.Create();
            var eng = new Engine(pack.Map, RuleSet.Game());
            var s = new GameSession(pack, eng);
            sb.AppendLine("规则：" + eng.Rules + "，整块摆放可翻转=" + eng.Rules.AllowFlipPlacement);

            for (int li = 0; li < pack.Levels.Count; li++)
            {
                Level lv = pack.Levels[li];
                check(s.Cur == li, "第 " + (li + 1) + " 关开始时 Cur=" + s.Cur);
                var events = new List<GameEvent>();
                foreach (AnswerCell a in lv.Answer)
                {
                    Pos p = pack.Map.Global(lv.Part, a.R, a.C);
                    check(s.Drop(new[] { new AtomAt(p, a.Kind) }, li), "第 " + (li + 1) + " 关放不下 " + a.Kind + " @" + p);
                    events.AddRange(s.Progress());
                }
                sb.AppendLine("第 " + (li + 1) + " 关 事件：" + string.Join(" ", events.Select(e => e.Type + (e.Who != null ? ":" + e.Who : "") + (e.Combo != null ? ":" + e.Combo : ""))));
                check(s.IsLit(lv), "第 " + (li + 1) + " 关没有点亮");
                foreach (string f in lv.Fresh) check(s.Unlocked.Contains(f), "新组合 " + f + " 没有解锁");

                string json = JsonUtility.ToJson(s.ToSave());
                var s2 = new GameSession(pack, eng);
                s2.LoadFrom(JsonUtility.FromJson<SaveData>(json));
                check(s2.Atoms.Count == s.Atoms.Count && s2.Lit.SetEquals(s.Lit) && s2.Cur == s.Cur, "第 " + (li + 1) + " 关存档往返不一致（JsonUtility）");

                StoryResult r = s.FinishStory(li);
                sb.AppendLine("   叙事结束：收录 [" + string.Join("、", r.Collected) + "] 补给 " + (r.Supply != null ? r.Supply.Label : "无") + " 前进=" + r.Advanced + " 结束=" + r.Ended);
                if (li < pack.Levels.Count - 1) check(r.Advanced && s.Cur == li + 1, "没有进入下一关");
                else check(r.Ended && s.Ended, "最后一关没有结束");
            }

            s.Ended = false;
            s.Cur = pack.Levels.Count - 1;
            Level l1 = pack.Levels[0];
            AnswerCell first = l1.Answer[0];
            Pos fp = pack.Map.Global(l1.Part, first.R, first.C);
            s.Remove(new[] { fp });
            check(s.Progress().Any(e => e.Type == GameEventType.LevelDimmed && e.Level == 0), "回改后第 1 关没有变暗");
            check(s.Drop(new[] { new AtomAt(fp, first.Kind) }, 0), "回改放回失败");
            check(s.Progress().Any(e => e.Type == GameEventType.LevelRelit && e.Level == 0), "放回后第 1 关没有重新点亮");

            var a0 = s.ComboFootprint("tingqian", 0, false).Select(c => c.R + "," + c.C);
            check(a0.SequenceEqual(s.ComboFootprint("tingqian", 0, true).Select(c => c.R + "," + c.C)), "整块摆放不应该能翻转");
            check(!a0.SequenceEqual(s.ComboFootprint("tingqian", 1, false).Select(c => c.R + "," + c.C)), "旋转应当改变形状");

            sb.AppendLine(bad == 0 ? "模拟通关：全部通过" : "模拟通关：有 " + bad + " 处问题");
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "WuyuanSim.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(true));
            if (bad == 0) Debug.Log("Wuyuan 模拟通关通过。报告：" + path + "\n" + sb);
            else Debug.LogError("Wuyuan 模拟通关发现问题。报告：" + path + "\n" + sb);
        }
    }
}
