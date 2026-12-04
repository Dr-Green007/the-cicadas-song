using System.Text;
using System.Text.RegularExpressions;

namespace thecicadassong
{
    public enum Op { Say, Narr, Thought, Poem, System, Board, Loc, Choice, Bg, Clear, Show, Hide, Fx, Jump, Cond, End, Red, Blue, If }

    //Один шаг сценария
    public class Node
    {
        public Op Kind;
        public string Who = "";
        public string Pose = "";
        public string Text = "";
        public int Target;                          //для Jump
        public List<string> Options = new();        //для Choice
        public List<int> Targets = new();           //для Choice

        //Эти узлы ждут клика игрока
        public bool IsBlocking =>
    Kind is Op.Say or Op.Narr or Op.Thought or Op.Poem or Op.System or Op.Board or Op.Loc or Op.Choice or Op.Red or Op.Blue;
    }

    public class StoryScript
    {
        public string Title = "";
        public List<Node> Nodes = new();

        private readonly Stack<Node> _whens = new();
        private sealed class IfCtx
        {
            public Node Condition = null!;
            public Node? EndJump;
        }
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
            var ifStack = new Stack<IfCtx>();

            foreach (var raw in lines)
            {
                var line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line[0] == '#') continue;   //пустые и комментарии

                if (line[0] == '@')
                {
                    script.ParseCommand(line, stack, ifStack);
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

        private void ParseCommand(string line, Stack<ChoiceCtx> stack, Stack<IfCtx> ifStack)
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

            else if (cmd == "@red") Add(Op.Red, text: arg);
            else if (cmd == "@blue") Add(Op.Blue, text: arg);

            else if (cmd == "@if")
            {
                var condition = Add(Op.If, text: arg);
                ifStack.Push(new IfCtx { Condition = condition });
            }
            else if (cmd == "@else")
            {
                if (ifStack.Count == 0)
                    throw new FormatException("@else без соответствующего @if.");

                var ctx = ifStack.Peek();

                if (ctx.EndJump != null)
                    throw new FormatException("Для одного @if найдено больше одного @else.");

                ctx.EndJump = Add(Op.Jump);
                ctx.Condition.Target = Nodes.Count;
            }
            else if (cmd == "@endif")
            {
                if (ifStack.Count == 0)
                    throw new FormatException("@endif без соответствующего @if.");

                var ctx = ifStack.Pop();
                int end = Nodes.Count;

                if (ctx.EndJump != null)
                    ctx.EndJump.Target = end;
                else
                    ctx.Condition.Target = end;
            }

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
                    var jump = Add(Op.Jump);
                    ctx.Jumps.Add(jump);
                }
                ctx.Choice.Options.Add(arg);
                ctx.Choice.Targets.Add(Nodes.Count);
            }
            else if (cmd == "@when")
            {
                var p = arg.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (p.Length >= 2)
                    _whens.Push(Add(Op.Cond, who: p[0], text: p[1]));
            }
            else if (cmd == "@endwhen")
            {
                if (_whens.Count > 0) _whens.Pop().Target = Nodes.Count;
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
