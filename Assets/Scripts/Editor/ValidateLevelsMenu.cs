using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Wuyuan.Logic;

namespace Wuyuan.EditorTools
{
    /// <summary>
    /// 菜单：Wuyuan/Validate Levels。对关卡数据跑校验，结果输出到 Console，
    /// 同时写入 项目根目录/Logs/WuyuanValidation.txt。
    /// 每次分别用两套规则各跑一遍：
    ///   1. demo v4 规则（接受镜像）：应当全部通过，用来确认 C# 移植和原版一致；
    ///   2. 当前规则（只旋转，不镜像）：看关卡在去掉镜像之后是否仍然成立。
    /// </summary>
    public static class ValidateLevelsMenu
    {
        [MenuItem("Wuyuan/Validate Levels")]
        public static void Quick()
        {
            Run(ValidationMode.Quick);
        }

        [MenuItem("Wuyuan/Validate Levels (Full, slow)")]
        public static void Full()
        {
            Run(ValidationMode.Full);
        }

        static void Run(ValidationMode mode)
        {
            var sets = new[]
            {
                new { Title = "A. demo v4 规则（接受镜像，用来核对移植是否和原版一致）", Rules = RuleSet.DemoV4() },
                new { Title = "B. 当前规则（只旋转，不镜像）", Rules = RuleSet.Default() },
            };

            var sb = new StringBuilder();
            sb.AppendLine("校验模式：" + (mode == ValidationMode.Full ? "Full" : "Quick") + "    " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            var summary = new StringBuilder();
            try
            {
                for (int i = 0; i < sets.Length; i++)
                {
                    EditorUtility.DisplayProgressBar("Wuyuan 关卡校验", sets[i].Title, (float)i / sets.Length);
                    LevelPack pack = DemoV4Pack.Create();
                    var validator = new Validator(pack, sets[i].Rules);
                    ValidationReport rep = validator.Run(mode);

                    sb.AppendLine();
                    sb.AppendLine("==================== " + sets[i].Title + " ====================");
                    sb.AppendLine(rep.Text);

                    summary.AppendLine(sets[i].Title);
                    summary.AppendLine("  结果：" + (rep.Passed ? "全部通过" : "有 " + rep.Problems + " 处问题") + "，用时 " + rep.Seconds.ToString("0.0") + " 秒");
                    foreach (LevelReport lv in rep.Levels)
                        if (lv.Problems.Count > 0)
                            summary.AppendLine("  第 " + (lv.Index + 1) + " 关 " + lv.Name + "：" + lv.Problems.Count + " 个问题");
                }
            }
            catch (Exception e)
            {
                Debug.LogError("Wuyuan 校验出错：" + e);
                throw;
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            string text = "【汇总】\n" + summary + "\n" + sb;
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "WuyuanValidation.txt"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text, new UTF8Encoding(true));
            Debug.Log("Wuyuan 关卡校验完成，完整报告：" + path + "\n\n" + text);
        }
    }
}
