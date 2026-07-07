
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;

namespace Lab3PA
{
    // ViewModel клітинки: описує, як малювати одну кнопку
    // Цей клас використовується у XAML для прив'язкі даних (Binding)
    public class CellVM
    {
        public int Row { get; set; }
        public int Col { get; set; }
        public Player Piece { get; set; }
        public bool IsSelected { get; set; }

        // Допоміжна властивість для XAML: чи є фішка в клітинці
        public bool HasPiece => Piece != Player.Empty;

        // Колір фішки: Білі - WhiteSmoke, Чорні - Black
        public IBrush PieceBrush => Piece switch
        {
            Player.White => Brushes.WhiteSmoke,
            Player.Black => Brushes.Black,
            _ => Brushes.Transparent
        };

        // Колір фону (ефект шахівниці)
        public IBrush BackgroundBrush => (Row + Col) % 2 == 0 ? Brushes.LightGray : Brushes.Gray;
    }

    public partial class MainWindow : Window
    {
        private GameState _game;
        private ObservableCollection<CellVM> _boardCells; // Колекція для прив'язки до UI
        private CellVM? _selectedCell; // Фішка, яку вибрав гравець
        private bool _isPlayerTurn = true; // Чий зараз хід

        public MainWindow()
        {
            InitializeComponent();
            _game = new GameState();
            StartGame();
        }

        private void StartGame()
        {
            _game.Reset();
            _isPlayerTurn = true;
            _selectedCell = null;
            UpdateBoardUI();
            StatusText.Text = "Ваш хід (БІЛІ)";
            BoardContainer.IsEnabled = true;
        }

        // Перемальовує дошку на основі стану гри
        private void UpdateBoardUI()
        {
            _boardCells = new ObservableCollection<CellVM>();
            for (int r = 0; r < GameState.Rows; r++)
            {
                for (int c = 0; c < GameState.Cols; c++)
                {
                    _boardCells.Add(new CellVM
                    {
                        Row = r,
                        Col = c,
                        Piece = _game.Board[r, c],
                        IsSelected = _selectedCell != null && _selectedCell.Row == r && _selectedCell.Col == c
                    });
                }
            }

            BoardContainer.ItemsSource = _boardCells;
        }

        private void OnRestartClick(object? sender, RoutedEventArgs e)
        {
            StartGame();
        }

        // Обробка кліку по клітинці
        private void OnCellClick(object? sender, RoutedEventArgs e)
        {
            if (!_isPlayerTurn) return; // Якщо думає комп'ютер - ігноруємо кліки

            var button = sender as Button;
            var cellVm = button?.Tag as CellVM;
            if (cellVm == null) return;

            // 1. Якщо клікнули на свою фішку (Білі) - вибираємо її
            if (cellVm.Piece == Player.White)
            {
                _selectedCell = cellVm;
                UpdateBoardUI();
                return;
            }

            // 2. Якщо клікнули на ворога (Чорні) і у нас вже вибрана фішка - пробуємо атакувати
            if (_selectedCell != null && cellVm.Piece == Player.Black)
            {
                var legalMoves = _game.GetLegalMoves(Player.White);
                
                // Перевіряємо, чи є такий хід у списку дозволених правилами
                bool isValidMove = legalMoves.Any(m => 
                    m.FromR == _selectedCell.Row && m.FromC == _selectedCell.Col &&
                    m.ToR == cellVm.Row && m.ToC == cellVm.Col);

                if (isValidMove)
                {
                    var move = new Move(_selectedCell.Row, _selectedCell.Col, cellVm.Row, cellVm.Col);
                    PerformPlayerMove(move);
                }
            }
        }

        private async void PerformPlayerMove(Move move)
        {
            _game.MakeMove(move);
            _selectedCell = null;
            UpdateBoardUI();

            // Перевіряємо, чи виграв гравець (чи залишились ходи у чорних?)
            if (CheckGameOver(Player.Black)) return;

            // Передаємо хід комп'ютеру
            _isPlayerTurn = false;
            StatusText.Text = "Комп'ютер думає...";
            BoardContainer.IsEnabled = false; // Блокуємо поле

            // Невелика затримка для плавності (імітація роздумів)
            await Task.Delay(500);

            // Запускаємо AI в окремому потоці, щоб не "заморозити" вікно
            await Task.Run(() => PerformAiMove());
        }

        private void PerformAiMove()
        {
            Difficulty diff = Difficulty.Easy;
            
            // Отримуємо значення з ComboBox (потрібен Dispatcher, бо це елемент UI)
            Dispatcher.UIThread.Invoke(() =>
            {
                int idx = DifficultyCombo.SelectedIndex;
                diff = idx switch { 0 => Difficulty.Easy, 1 => Difficulty.Medium, 2 => Difficulty.Hard, _ => Difficulty.Easy };
            });

            // AI думає...
            var bestMove = AI.GetBestMove(_game, diff);

            // Виконуємо хід і оновлюємо UI (в головному потоці)
            Dispatcher.UIThread.Invoke(() =>
            {
                _game.MakeMove(bestMove);
                UpdateBoardUI();

                // Перевіряємо, чи виграв комп'ютер (чи залишились ходи у гравця?)
                if (CheckGameOver(Player.White)) return;

                // Повертаємо хід гравцю
                _isPlayerTurn = true;
                StatusText.Text = "Ваш хід (БІЛІ)";
                BoardContainer.IsEnabled = true;
            });
        }

        private bool CheckGameOver(Player nextPlayer)
        {
            var moves = _game.GetLegalMoves(nextPlayer);
            if (moves.Count == 0)
            {
                // Якщо у наступного гравця немає ходів - він програв
                string winner = nextPlayer == Player.White ? "Комп'ютер (Чорні)" : "Ви (Білі)";
                StatusText.Text = $"ГРУ ЗАВЕРШЕНО! Переміг: {winner}";
                StatusText.Foreground = Brushes.Red;
                BoardContainer.IsEnabled = false;
                return true;
            }
            return false;
        }
    }
}