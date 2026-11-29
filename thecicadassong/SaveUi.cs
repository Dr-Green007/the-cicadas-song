using Microsoft.VisualBasic;

namespace thecicadassong
{
    public static class SaveUi
    {
        public static void Save(GameState state)
        {
            var name = Interaction.InputBox(
                "Имя сохранения (1–32 символа):",
                "Сохранить игру",
                state.PlayerName);

            if (string.IsNullOrWhiteSpace(name)) return;

            name = name.Trim();
            if (name.Length > 32)
            {
                MessageBox.Show("Имя: 1–32 символа.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show("Имя содержит недопустимые символы.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            state.PlayerName = name;

            if (SaveManager.Exists(name))
            {
                var ok = MessageBox.Show(
                    $"Сохранение «{name}» уже есть. Перезаписать?",
                    "Песнь цикад", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ok != DialogResult.Yes) return;
            }

            if (SaveManager.Save(state, out var err))
                MessageBox.Show("Игра сохранена.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            else
                MessageBox.Show($"Не удалось сохранить:\n{err}", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        public static GameState? PickLoad()
        {
            var saves = SaveManager.ListSaves();

            if (saves.Count == 0)
            {
                MessageBox.Show("Нет сохранений.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return null;
            }

            var lines = new List<string>();
            for (int i = 0; i < saves.Count; i++)
                lines.Add($"{i + 1}. {saves[i]}");

            var input = Interaction.InputBox(
                $"Выберите сохранение (номер или имя):\n\n{string.Join("\n", lines)}",
                "Загрузить игру", "1");

            if (string.IsNullOrWhiteSpace(input)) return null;
            input = input.Trim();

            string chosen;
            if (int.TryParse(input, out var num) && num >= 1 && num <= saves.Count)
                chosen = saves[num - 1];
            else if (saves.Contains(input))
                chosen = input;
            else
            {
                MessageBox.Show("Такого сохранения нет.", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }

            var data = SaveManager.Load(chosen, out var err);
            if (data is null)
            {
                MessageBox.Show($"Не удалось загрузить:\n{err}", "Песнь цикад",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
            return data;
        }
    }
}
