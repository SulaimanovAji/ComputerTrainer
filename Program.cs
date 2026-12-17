using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace ComputerTrainer;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}


public sealed class MainForm : Form
{
    private readonly Random random = new();

    private readonly Panel page = new();
    private readonly Label statusLabel = new();

    private readonly System.Windows.Forms.Timer typingTimer = new();
    private readonly System.Windows.Forms.Timer memoryTimer = new();
    private readonly System.Windows.Forms.Timer attentionTimer = new();

    // Данные статистики сохраняются только на время текущего запуска программы.
    private int completedTrainings;
    private string lastMode = "Нет данных";
    private string lastResult = "Нет данных";
    private DateTime? lastTrainingDate;
    private double bestTypingSpeed;

    // Данные тренажёра печати.
    private readonly string typingSample =
        "Компьютерный тренажёр помогает развивать память, внимание и скорость печати.";
    private TextBox? typingInput;
    private Label? typingStatsLabel;
    private DateTime typingStartedAt;
    private bool typingRunning;
    private bool typingFinished;
    private double typingLastSpeed;

    // Данные тренажёра памяти.
    private Label? memorySequenceLabel;
    private TextBox? memoryInput;
    private Button? memoryCheckButton;
    private string memorySequence = string.Empty;
    private bool memoryChecked;

    // Данные математического тренажёра.
    private Label? mathQuestionLabel;
    private Label? mathProgressLabel;
    private Label? mathFeedbackLabel;
    private TextBox? mathAnswerInput;
    private Button? mathSubmitButton;
    private int mathQuestionNumber;
    private int mathScore;
    private int mathCurrentAnswer;
    private bool mathActive;

    // Данные тренажёра внимания.
    private FlowLayoutPanel? attentionGrid;
    private Label? attentionTimeLabel;
    private Label? attentionMessageLabel;
    private DateTime attentionStartedAt;
    private bool attentionRunning;

    public MainForm()
    {
        Text = "Компьютерный тренажёр";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(1000, 650);
        MinimumSize = new Size(850, 550);
        Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        BackColor = Color.White;

        BuildLayout();

        typingTimer.Interval = 250;
        typingTimer.Tick += TypingTimer_Tick;

        memoryTimer.Interval = 4000;
        memoryTimer.Tick += MemoryTimer_Tick;

        attentionTimer.Interval = 100;
        attentionTimer.Tick += AttentionTimer_Tick;

        FormClosing += (_, _) => StopAllTimers();

        ShowHome();
    }

    private void BuildLayout()
    {
        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Margin = Padding.Empty,
            Padding = Padding.Empty,
            ColumnCount = 2,
            RowCount = 3,
            BackColor = Color.White
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 215));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 27));

        var header = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.WhiteSmoke
        };
        var appTitle = new Label
        {
            Text = "КОМПЬЮТЕРНЫЙ ТРЕНАЖЁР",
            AutoSize = true,
            Location = new Point(22, 10),
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = Color.FromArgb(35, 35, 35)
        };
        var appSubtitle = new Label
        {
            Text = "Простые упражнения для тренировки навыков",
            AutoSize = true,
            Location = new Point(24, 43),
            Font = new Font("Segoe UI", 9F),
            ForeColor = Color.DimGray
        };
        header.Controls.Add(appTitle);
        header.Controls.Add(appSubtitle);

        var navigationPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(245, 245, 245),
            Padding = new Padding(8)
        };
        var navigation = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            BackColor = Color.FromArgb(245, 245, 245),
            Padding = new Padding(2)
        };
        navigationPanel.Controls.Add(navigation);

        AddNavigationButton(navigation, "Главная", ShowHome);
        AddNavigationButton(navigation, "Тренажёр печати", ShowTyping);
        AddNavigationButton(navigation, "Тренажёр памяти", ShowMemory);
        AddNavigationButton(navigation, "Математический тренажёр", ShowMath);
        AddNavigationButton(navigation, "Тренажёр внимания", ShowAttention);
        AddNavigationButton(navigation, "Результаты", ShowResults);

        page.Dock = DockStyle.Fill;
        page.BackColor = Color.White;

        var statusPanel = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Gainsboro
        };
        statusLabel.Dock = DockStyle.Fill;
        statusLabel.TextAlign = ContentAlignment.MiddleLeft;
        statusLabel.Padding = new Padding(10, 0, 0, 0);
        statusLabel.Text = "Готово к работе";
        statusPanel.Controls.Add(statusLabel);

        layout.Controls.Add(header, 0, 0);
        layout.SetColumnSpan(header, 2);
        layout.Controls.Add(navigationPanel, 0, 1);
        layout.Controls.Add(page, 1, 1);
        layout.Controls.Add(statusPanel, 0, 2);
        layout.SetColumnSpan(statusPanel, 2);

        Controls.Add(layout);
    }

    private void AddNavigationButton(FlowLayoutPanel navigation, string text, Action action)
    {
        var button = new Button
        {
            Text = text,
            Width = 185,
            Height = 42,
            Margin = new Padding(0, 3, 0, 5),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(8, 0, 0, 0),
            Font = new Font("Segoe UI", 9.5F),
            FlatStyle = FlatStyle.Standard
        };
        button.Click += (_, _) => action();
        navigation.Controls.Add(button);
    }

    private FlowLayoutPanel BeginPage(string title, string description)
    {
        StopAllTimers();
        page.Controls.Clear();

        var content = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            Padding = new Padding(26, 22, 26, 20),
            BackColor = Color.White
        };
        content.SizeChanged += (_, _) => FitWideControls(content);
        page.Controls.Add(content);

        AddWide(content, MakeLabel(title, 19F, true));
        AddWide(content, MakeLabel(description, 9.5F, false, Color.DimGray));
        return content;
    }

    private static Label MakeLabel(string text, float fontSize = 10F, bool bold = false,
        Color? color = null)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Font = new Font("Segoe UI", fontSize, bold ? FontStyle.Bold : FontStyle.Regular),
            ForeColor = color ?? Color.FromArgb(35, 35, 35),
            Margin = new Padding(0, 0, 0, 10)
        };
    }

    private static Button MakeButton(string text, int width = 175)
    {
        return new Button
        {
            Text = text,
            Width = width,
            Height = 38,
            Margin = new Padding(0, 4, 10, 8),
            Font = new Font("Segoe UI", 9.5F),
            FlatStyle = FlatStyle.Standard
        };
    }

    private static void AddWide(FlowLayoutPanel content, Control control)
    {
        control.Tag = "wide";
        control.Margin = new Padding(0, 0, 0, 12);
        content.Controls.Add(control);
        FitWideControls(content);
    }

    private static void FitWideControls(FlowLayoutPanel content)
    {
        int width = Math.Max(280, content.ClientSize.Width - content.Padding.Horizontal - 18);
        foreach (Control control in content.Controls)
        {
            if (!object.Equals(control.Tag, "wide"))
                continue;

            if (control is Label label)
            {
                label.MaximumSize = new Size(width, 0);
            }
            else
            {
                control.Width = width;
            }
        }
    }

    private void SetStatus(string message)
    {
        statusLabel.Text = message;
    }

    private void StopAllTimers()
    {
        typingTimer.Stop();
        memoryTimer.Stop();
        attentionTimer.Stop();
        typingRunning = false;
        attentionRunning = false;
        mathActive = false;
    }

    // -------------------- Главная страница --------------------

    private void ShowHome()
    {
        var content = BeginPage("Главная страница",
            "Выберите один из разделов в меню слева, чтобы начать тренировку.");

        AddWide(content, MakeLabel(
            "Программа включает четыре упражнения: тренировку печати, памяти, " +
            "математических навыков и внимания. После выполнения заданий результаты " +
            "отображаются в отдельном разделе.", 10F));

        AddWide(content, MakeLabel("Доступные режимы", 12F, true));
        AddWide(content, MakeLabel("1. Тренажёр печати — перепечатайте текст и посмотрите скорость и точность.", 10F));
        AddWide(content, MakeLabel("2. Тренажёр памяти — запомните последовательность из пяти цифр.", 10F));
        AddWide(content, MakeLabel("3. Математический тренажёр — решите десять примеров.", 10F));
        AddWide(content, MakeLabel("4. Тренажёр внимания — найдите число 7 среди других чисел.", 10F));

        AddWide(content, MakeLabel("Статистика текущего запуска", 12F, true));
        AddWide(content, MakeLabel($"Выполнено тренировок: {completedTrainings}", 10F));
        AddWide(content, MakeLabel(
            $"Лучший результат печати: {(bestTypingSpeed > 0 ? bestTypingSpeed.ToString("0") + " знаков/мин" : "пока нет")}", 10F));
        AddWide(content, MakeLabel($"Последний режим: {lastMode}", 10F));

        SetStatus("Главная страница");
    }

    // -------------------- Тренажёр печати --------------------

    private void ShowTyping()
    {
        typingRunning = false;
        typingFinished = false;
        typingLastSpeed = 0;
        var content = BeginPage("Тренажёр печати",
            "Перепечатайте предложенный текст. Отсчёт начнётся после ввода первого символа.");

        AddWide(content, MakeLabel("Текст для набора:", 11F, true));
        AddWide(content, MakeLabel(typingSample, 11F));

        typingInput = new TextBox
        {
            Multiline = true,
            Height = 125,
            ScrollBars = ScrollBars.Vertical,
            Font = new Font("Segoe UI", 11F),
            AcceptsReturn = true,
            AcceptsTab = true,
            MaxLength = typingSample.Length
        };
        typingInput.TextChanged += (_, _) => UpdateTypingStats();
        AddWide(content, typingInput);

        typingStatsLabel = MakeLabel("Время: 0 сек. | Скорость: 0 знаков/мин | Точность: 100%", 10F, true);
        AddWide(content, typingStatsLabel);

        var resetButton = MakeButton("Начать заново");
        resetButton.Click += (_, _) => ResetTyping();
        content.Controls.Add(resetButton);

        SetStatus("Тренажёр печати");
    }

    private void UpdateTypingStats()
    {
        if (typingInput == null || typingStatsLabel == null || typingFinished)
            return;

        string typedText = typingInput.Text;
        if (typedText.Length > 0 && !typingRunning)
        {
            typingStartedAt = DateTime.Now;
            typingRunning = true;
            typingTimer.Start();
        }

        double seconds = typingRunning
            ? Math.Max(0.25, (DateTime.Now - typingStartedAt).TotalSeconds)
            : 0;

        int correctCharacters = 0;
        int checkLength = Math.Min(typedText.Length, typingSample.Length);
        for (int i = 0; i < checkLength; i++)
        {
            if (typedText[i] == typingSample[i])
                correctCharacters++;
        }

        double accuracy = typedText.Length == 0
            ? 100
            : (double)correctCharacters / typedText.Length * 100;

        typingLastSpeed = seconds <= 0
            ? 0
            : typedText.Length / (seconds / 60.0);

        typingStatsLabel.Text =
            $"Время: {seconds:0} сек. | Скорость: {typingLastSpeed:0} знаков/мин | Точность: {accuracy:0}%";

        if (typedText == typingSample)
        {
            typingFinished = true;
            typingRunning = false;
            typingTimer.Stop();
            RecordResult("Тренажёр печати",
                $"Скорость: {typingLastSpeed:0} знаков/мин; точность: {accuracy:0}%");
            SetStatus("Тренировка печати завершена");
            MessageBox.Show(
                $"Текст набран полностью!\nСкорость: {typingLastSpeed:0} знаков/мин\nТочность: {accuracy:0}%",
                "Результат", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void TypingTimer_Tick(object? sender, EventArgs e)
    {
        UpdateTypingStats();
    }

    private void ResetTyping()
    {
        typingTimer.Stop();
        typingRunning = false;
        typingFinished = false;
        typingLastSpeed = 0;
        if (typingInput != null)
            typingInput.Clear();
        if (typingStatsLabel != null)
            typingStatsLabel.Text = "Время: 0 сек. | Скорость: 0 знаков/мин | Точность: 100%";
        typingInput?.Focus();
        SetStatus("Можно начать набор текста");
    }

    // -------------------- Тренажёр памяти --------------------

    private void ShowMemory()
    {
        memorySequence = string.Empty;
        memoryChecked = false;
        var content = BeginPage("Тренажёр памяти",
            "Запомните последовательность из пяти цифр. Через четыре секунды она скроется.");

        memorySequenceLabel = MakeLabel("Нажмите кнопку «Начать», чтобы увидеть число.", 15F, true);
        AddWide(content, memorySequenceLabel);

        memoryInput = new TextBox
        {
            Width = 260,
            Height = 32,
            Font = new Font("Segoe UI", 12F),
            MaxLength = 5,
            Enabled = false
        };
        memoryInput.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        };
        AddWide(content, MakeLabel("Введите запомненные цифры:", 10F));
        AddWide(content, memoryInput);

        var buttonsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Width = 600,
            Margin = new Padding(0)
        };
        var startButton = MakeButton("Начать заново");
        startButton.Click += (_, _) => StartMemory();

        memoryCheckButton = MakeButton("Проверить");
        memoryCheckButton.Enabled = false;
        memoryCheckButton.Click += (_, _) => CheckMemory();

        buttonsPanel.Controls.Add(startButton);
        buttonsPanel.Controls.Add(memoryCheckButton);
        AddWide(content, buttonsPanel);

        SetStatus("Тренажёр памяти");
    }

    private void StartMemory()
    {
        memoryTimer.Stop();
        memorySequence = random.Next(10000, 100000).ToString();
        memoryChecked = false;

        if (memorySequenceLabel != null)
            memorySequenceLabel.Text = "Запомните число: " + memorySequence;
        if (memoryInput != null)
        {
            memoryInput.Clear();
            memoryInput.Enabled = false;
        }
        if (memoryCheckButton != null)
            memoryCheckButton.Enabled = false;

        memoryTimer.Start();
        SetStatus("Запомните число — через 4 секунды оно скроется");
    }

    private void MemoryTimer_Tick(object? sender, EventArgs e)
    {
        memoryTimer.Stop();
        if (memorySequenceLabel != null)
            memorySequenceLabel.Text = "Число скрыто. Введите его в поле ниже.";
        if (memoryInput != null)
        {
            memoryInput.Enabled = true;
            memoryInput.Focus();
        }
        if (memoryCheckButton != null)
            memoryCheckButton.Enabled = true;
        SetStatus("Введите запомненную последовательность");
    }

    private void CheckMemory()
    {
        if (memoryChecked)
            return;
        if (memoryInput == null || memoryInput.Text.Length != 5)
        {
            MessageBox.Show("Введите все пять цифр.", "Проверка",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        memoryChecked = true;
        bool isCorrect = memoryInput.Text == memorySequence;
        string result = isCorrect ? "Ответ верный" : "Ответ неверный";
        RecordResult("Тренажёр памяти", result);

        if (memoryCheckButton != null)
            memoryCheckButton.Enabled = false;
        if (memoryInput != null)
            memoryInput.Enabled = false;
        SetStatus(result);
        MessageBox.Show(
            isCorrect ? "Правильно! Вы запомнили последовательность." :
                $"Неверно. Правильная последовательность: {memorySequence}",
            "Результат", MessageBoxButtons.OK,
            isCorrect ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
    }

    // -------------------- Математический тренажёр --------------------

    private void ShowMath()
    {
        mathActive = false;
        var content = BeginPage("Математический тренажёр",
            "Решите десять примеров. За каждый правильный ответ начисляется один балл.");

        mathProgressLabel = MakeLabel("Задание ещё не начато.", 10F, true);
        AddWide(content, mathProgressLabel);

        mathQuestionLabel = MakeLabel("Нажмите «Начать», чтобы получить первый пример.", 17F, true);
        AddWide(content, mathQuestionLabel);

        AddWide(content, MakeLabel("Ваш ответ:", 10F));
        mathAnswerInput = new TextBox
        {
            Width = 260,
            Font = new Font("Segoe UI", 12F),
            Enabled = false
        };
        mathAnswerInput.KeyPress += (_, e) =>
        {
            if (!char.IsControl(e.KeyChar) && !char.IsDigit(e.KeyChar))
                e.Handled = true;
        };
        AddWide(content, mathAnswerInput);

        mathFeedbackLabel = MakeLabel(string.Empty, 10F);
        AddWide(content, mathFeedbackLabel);

        var buttonsPanel = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Margin = new Padding(0)
        };
        var startButton = MakeButton("Начать заново");
        startButton.Click += (_, _) => StartMath();

        mathSubmitButton = MakeButton("Ответить");
        mathSubmitButton.Enabled = false;
        mathSubmitButton.Click += (_, _) => SubmitMathAnswer();

        buttonsPanel.Controls.Add(startButton);
        buttonsPanel.Controls.Add(mathSubmitButton);
        AddWide(content, buttonsPanel);

        SetStatus("Математический тренажёр");
    }

    private void StartMath()
    {
        mathQuestionNumber = 1;
        mathScore = 0;
        mathActive = true;
        if (mathAnswerInput != null)
        {
            mathAnswerInput.Clear();
            mathAnswerInput.Enabled = true;
        }
        if (mathSubmitButton != null)
            mathSubmitButton.Enabled = true;
        if (mathFeedbackLabel != null)
            mathFeedbackLabel.Text = string.Empty;

        LoadMathQuestion();
        mathAnswerInput?.Focus();
        SetStatus("Математическая тренировка начата");
    }

    private void LoadMathQuestion()
    {
        if (mathQuestionLabel == null || mathProgressLabel == null)
            return;

        int first = random.Next(2, 21);
        int second = random.Next(2, 21);
        int operation = random.Next(3);
        string sign;

        if (operation == 0)
        {
            sign = "+";
            mathCurrentAnswer = first + second;
        }
        else if (operation == 1)
        {
            if (second > first)
                (first, second) = (second, first);
            sign = "−";
            mathCurrentAnswer = first - second;
        }
        else
        {
            first = random.Next(2, 11);
            second = random.Next(2, 11);
            sign = "×";
            mathCurrentAnswer = first * second;
        }

        mathQuestionLabel.Text = $"{first} {sign} {second} = ?";
        mathProgressLabel.Text = $"Пример {mathQuestionNumber} из 10. Правильных ответов: {mathScore}";
    }

    private void SubmitMathAnswer()
    {
        if (!mathActive || mathAnswerInput == null)
            return;

        if (!int.TryParse(mathAnswerInput.Text, out int userAnswer))
        {
            MessageBox.Show("Введите целое число.", "Неверный ввод",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            mathAnswerInput.Focus();
            return;
        }

        bool isCorrect = userAnswer == mathCurrentAnswer;
        if (isCorrect)
            mathScore++;

        string feedback = isCorrect
            ? "Верно!"
            : $"Неверно. Правильный ответ: {mathCurrentAnswer}.";
        if (mathFeedbackLabel != null)
            mathFeedbackLabel.Text = feedback;

        mathAnswerInput.Clear();
        MessageBox.Show(feedback, "Проверка ответа", MessageBoxButtons.OK,
            isCorrect ? MessageBoxIcon.Information : MessageBoxIcon.Warning);

        if (mathQuestionNumber >= 10)
        {
            FinishMath();
            return;
        }

        mathQuestionNumber++;
        LoadMathQuestion();
        mathAnswerInput.Focus();
    }

    private void FinishMath()
    {
        mathActive = false;
        if (mathQuestionLabel != null)
            mathQuestionLabel.Text = "Тренировка завершена.";
        if (mathProgressLabel != null)
            mathProgressLabel.Text = $"Итоговый результат: {mathScore} из 10 баллов.";
        if (mathAnswerInput != null)
            mathAnswerInput.Enabled = false;
        if (mathSubmitButton != null)
            mathSubmitButton.Enabled = false;

        RecordResult("Математический тренажёр", $"Набрано {mathScore} из 10 баллов");
        SetStatus("Математическая тренировка завершена");
        MessageBox.Show($"Примеры закончились. Ваш результат: {mathScore} из 10.",
            "Итог", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // -------------------- Тренажёр внимания --------------------

    private void ShowAttention()
    {
        var content = BeginPage("Тренажёр внимания",
            "Нажмите «Начать», затем как можно быстрее найдите кнопку с числом 7.");

        attentionTimeLabel = MakeLabel("Время: 0,0 сек.", 11F, true);
        AddWide(content, attentionTimeLabel);

        attentionMessageLabel = MakeLabel("После запуска появится набор из 15 числовых кнопок.", 10F);
        AddWide(content, attentionMessageLabel);

        attentionGrid = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = true,
            Width = 520,
            MaximumSize = new Size(570, 0),
            Margin = new Padding(0, 0, 0, 12)
        };
        AddWide(content, attentionGrid);

        var startButton = MakeButton("Начать заново");
        startButton.Click += (_, _) => StartAttention();
        content.Controls.Add(startButton);

        SetStatus("Тренажёр внимания");
    }

    private void StartAttention()
    {
        if (attentionGrid == null)
            return;

        attentionTimer.Stop();
        attentionRunning = false;
        attentionGrid.Controls.Clear();

        var numbers = new List<int>();
        for (int i = 0; i < 15; i++)
        {
            int value;
            do
            {
                value = random.Next(1, 10);
            } while (value == 7);
            numbers.Add(value);
        }

        int targetPosition = random.Next(numbers.Count);
        numbers[targetPosition] = 7;

        // Перемешивание расположения кнопок.
        numbers = numbers.OrderBy(_ => random.Next()).ToList();

        foreach (int number in numbers)
        {
            var numberButton = new Button
            {
                Text = number.ToString(),
                Width = 68,
                Height = 52,
                Margin = new Padding(5),
                Font = new Font("Segoe UI", 13F),
                FlatStyle = FlatStyle.Standard
            };
            numberButton.Click += (_, _) => HandleAttentionClick(number);
            attentionGrid.Controls.Add(numberButton);
        }

        attentionStartedAt = DateTime.Now;
        attentionRunning = true;
        attentionTimer.Start();
        if (attentionTimeLabel != null)
            attentionTimeLabel.Text = "Время: 0,0 сек.";
        if (attentionMessageLabel != null)
            attentionMessageLabel.Text = "Найдите число 7.";
        SetStatus("Идёт поиск числа 7");
    }

    private void HandleAttentionClick(int number)
    {
        if (!attentionRunning)
            return;

        if (number != 7)
        {
            if (attentionMessageLabel != null)
                attentionMessageLabel.Text = "Это не 7. Продолжайте поиск.";
            return;
        }

        attentionRunning = false;
        attentionTimer.Stop();
        double seconds = (DateTime.Now - attentionStartedAt).TotalSeconds;

        if (attentionTimeLabel != null)
            attentionTimeLabel.Text = $"Время: {seconds:0.0} сек.";
        if (attentionMessageLabel != null)
            attentionMessageLabel.Text = "Правильно! Вы нашли число 7.";
        if (attentionGrid != null)
        {
            foreach (Control control in attentionGrid.Controls)
                control.Enabled = false;
        }

        RecordResult("Тренажёр внимания", $"Время поиска: {seconds:0.0} сек.");
        SetStatus("Тренировка внимания завершена");
        MessageBox.Show($"Число 7 найдено!\nВремя: {seconds:0.0} сек.",
            "Результат", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    private void AttentionTimer_Tick(object? sender, EventArgs e)
    {
        if (!attentionRunning || attentionTimeLabel == null)
            return;

        double seconds = (DateTime.Now - attentionStartedAt).TotalSeconds;
        attentionTimeLabel.Text = $"Время: {seconds:0.0} сек.";
    }

    // -------------------- Результаты и статистика --------------------

    private void RecordResult(string mode, string result)
    {
        completedTrainings++;
        lastMode = mode;
        lastResult = result;
        lastTrainingDate = DateTime.Now;

        if (mode == "Тренажёр печати" && typingLastSpeed > bestTypingSpeed)
            bestTypingSpeed = typingLastSpeed;
    }

    private void ShowResults()
    {
        var content = BeginPage("Результаты",
            "Здесь отображается статистика, собранная с момента последнего запуска программы.");

        AddWide(content, MakeLabel($"Количество выполненных тренировок: {completedTrainings}", 11F));
        AddWide(content, MakeLabel(
            $"Лучшая скорость печати: {(bestTypingSpeed > 0 ? bestTypingSpeed.ToString("0") + " знаков/мин" : "нет данных")}", 11F));
        AddWide(content, MakeLabel($"Последний режим: {lastMode}", 11F));
        AddWide(content, MakeLabel($"Последний результат: {lastResult}", 11F));
        AddWide(content, MakeLabel(
            $"Дата последней тренировки: {(lastTrainingDate.HasValue ? lastTrainingDate.Value.ToString("dd.MM.yyyy HH:mm") : "нет данных")}", 11F));

        AddWide(content, MakeLabel(
            "Примечание: в этой версии статистика хранится в оперативной памяти и " +
            "сбрасывается после закрытия приложения.", 9.5F, false, Color.DimGray));

        var resetButton = MakeButton("Сбросить статистику", 190);
        resetButton.Click += (_, _) => ResetStatistics();
        content.Controls.Add(resetButton);

        SetStatus("Результаты текущего запуска");
    }

    private void ResetStatistics()
    {
        DialogResult answer = MessageBox.Show(
            "Вы действительно хотите сбросить всю статистику текущего запуска?",
            "Подтверждение", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

        if (answer != DialogResult.Yes)
            return;

        completedTrainings = 0;
        bestTypingSpeed = 0;
        lastMode = "Нет данных";
        lastResult = "Нет данных";
        lastTrainingDate = null;

        SetStatus("Статистика сброшена");
        ShowResults();
    }
}
