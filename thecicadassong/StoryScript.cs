using System.Text;
using System.Text.RegularExpressions;

namespace thecicadassong
{
    public enum Op { Say, Narr, Thought, Poem, System, Board, Loc, Choice, Bg, Clear, Show, Hide, Fx, Jump, End }

    // Один шаг сценария
    public class Node
    {
        public Op Kind;
        public string Who = "";
        public string Pose = "";
        public string Text = "";
        public int Target;                          // для Jump: индекс узла, куда прыгнуть
        public List<string> Options = new();        // для Choice: подписи кнопок
        public List<int> Targets = new();           // для Choice: индекс первого узла каждой ветки

        // Эти узлы ждут клика игрока, остальные выполняются сразу
        public bool IsBlocking =>
            Kind is Op.Say or Op.Narr or Op.Thought or Op.Poem or Op.System or Op.Board or Op.Loc or Op.Choice;
    }

    // Читает текстовый сценарий (Assets/story/chapterN.txt) в плоский список узлов
    public class StoryScript
    {
        public string Title = "";
        public List<Node> Nodes = new();

        private sealed class ChoiceCtx
        {
            public Node Choice = null!;
            public List<Node> Jumps = new();
        }

        private static readonly Regex SayRx = new(
            @"^>\s*(?<who>[^\[:]+?)\s*(\[(?<pose>[A-Za-z0-9_]+)\])?\s*:\s*(?<text>.*)$");

        public static StoryScript Load(string path) =>
            Parse(File.ReadAllLines(path, Encoding.UTF8));

        public static StoryScript Parse(IEnumerable<string> lines)
        {
            var script = new StoryScript();
            var stack = new Stack<ChoiceCtx>();

            foreach (var raw in lines)
            {
                var line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;   // пустые и комментарии

                if (line[0] == '@')
                {
                    script.ParseCommand(line, stack);
                }
                else if (line[0] == '~')
                {
                    script.Add(Op.Thought, text: line.Substring(1).Trim());
                }
                else if (line[0] == '>')
                {
                    var m = SayRx.Match(line);
                    if (m.Success)
                        script.Add(Op.Say, who: m.Groups["who"].Value.Trim(),
                                   pose: m.Groups["pose"].Value, text: m.Groups["text"].Value.Trim());
                    else
                        script.Add(Op.Narr, text: line);
                }
                else
                {
                    script.Add(Op.Narr, text: line);
                }
            }
            return script;
        }

        private Node Add(Op kind, string who = "", string pose = "", string text = "")
        {
            var n = new Node { Kind = kind, Who = who, Pose = pose, Text = text.Replace("\\n", "\n") };
            Nodes.Add(n);
            return n;
        }

        private void ParseCommand(string line, Stack<ChoiceCtx> stack)
        {
            int sp = line.IndexOf(' ');
            string cmd = (sp < 0 ? line : line.Substring(0, sp)).ToLowerInvariant();
            string arg = sp < 0 ? "" : line.Substring(sp + 1).Trim();

            if (cmd == "@chapter") Title = arg;
            else if (cmd == "@bg") Add(Op.Bg, text: arg);
            else if (cmd == "@clear") Add(Op.Clear);
            else if (cmd == "@show")
            {
                var p = arg.Split(' ', StringSplitOptions.RemoveEmptyEntries);

                if (p.Length > 0)
                {
                    Add(
                        Op.Show,
                        who: p[0],
                        pose: p.Length > 1 ? p[1] : "default",
                        text: p.Length > 2 ? p[2] : ""
                    );
                }
            }
            else if (cmd == "@hide") Add(Op.Hide, who: arg);
            else if (cmd == "@fx") Add(Op.Fx, text: arg);
            else if (cmd == "@loc") Add(Op.Loc, text: arg);
            else if (cmd == "@system") Add(Op.System, text: arg);
            else if (cmd == "@board") Add(Op.Board, text: arg);
            else if (cmd == "@narr") Add(Op.Narr, text: arg);
            else if (cmd == "@poem") Add(Op.Poem, text: arg);
            else if (cmd == "@end") Add(Op.End);
            else if (cmd == "@choice")
            {
                var node = Add(Op.Choice, text: arg);
                stack.Push(new ChoiceCtx { Choice = node });
            }
            else if (cmd == "@option")
            {
                if (stack.Count == 0) return;
                var ctx = stack.Peek();
                if (ctx.Choice.Options.Count > 0)
                {
                    // конец предыдущей ветки: прыжок в точку схождения (адрес допишем в @endchoice)
                    var jump = Add(Op.Jump);
                    ctx.Jumps.Add(jump);
                }
                ctx.Choice.Options.Add(arg);
                ctx.Choice.Targets.Add(Nodes.Count);
            }
            else if (cmd == "@endchoice")
            {
                if (stack.Count == 0) return;
                var ctx = stack.Pop();
                foreach (var j in ctx.Jumps) j.Target = Nodes.Count;
            }
        }
    }
}
