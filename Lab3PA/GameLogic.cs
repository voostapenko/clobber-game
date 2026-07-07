using System;
using System.Collections.Generic;

namespace Lab3PA
{
    public enum Player
    {
        Empty,
        White,
        Black
    }

    public enum Difficulty
    {
        Easy = 1,
        Medium = 3,
        Hard = 5
    }

    public struct Move
    {
        public int FromR, FromC;
        public int ToR, ToC;

        public Move(int fr, int fc, int tr, int tc)
        {
            FromR = fr;
            FromC = fc;
            ToR = tr;
            ToC = tc;
        }
    }

    public class GameState
    {
        public const int Rows = 6;
        public const int Cols = 5;
        public Player[,] Board { get; private set; }
        public Player CurrentPlayer { get; private set; }

        public GameState()
        {
            Board = new Player[Rows, Cols];
            Reset();
        }

        private GameState(Player[,] board, Player currentPlayer)
        {
            Board = (Player[,])board.Clone();
            CurrentPlayer = currentPlayer;
        }

        public void Reset()
        {
            CurrentPlayer = Player.White;
            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    Board[r, c] = (r + c) % 2 == 0 ? Player.White : Player.Black;
                }
            }
        }

        public List<Move> GetLegalMoves(Player player)
        {
            var moves = new List<Move>();
            int[] dr = { -1, 1, 0, 0 };
            int[] dc = { 0, 0, -1, 1 };

            for (int r = 0; r < Rows; r++)
            {
                for (int c = 0; c < Cols; c++)
                {
                    if (Board[r, c] == player)
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            int nr = r + dr[i];
                            int nc = c + dc[i];

                            if (nr >= 0 && nr < Rows && nc >= 0 && nc < Cols)
                            {
                                Player enemy = (player == Player.White) ? Player.Black : Player.White;

                                if (Board[nr, nc] == enemy)
                                {
                                    moves.Add(new Move(r, c, nr, nc));
                                }
                            }
                        }
                    }
                }
            }

            return moves;
        }

        public void MakeMove(Move move)
        {
            Board[move.ToR, move.ToC] = Board[move.FromR, move.FromC];
            Board[move.FromR, move.FromC] = Player.Empty;
            CurrentPlayer = (CurrentPlayer == Player.White) ? Player.Black : Player.White;
        }

        public GameState ApplyMove(Move move)
        {
            var newState = new GameState(Board, CurrentPlayer);
            newState.MakeMove(move);
            return newState;
        }
    }

    public static class AI
    {
        public static Move GetBestMove(GameState state, Difficulty difficulty)
        {
            if (difficulty == Difficulty.Easy)
            {
                var moves = state.GetLegalMoves(state.CurrentPlayer);
                if (moves.Count == 0) return new Move();
                return moves[new Random().Next(moves.Count)];
            }

            int depth = (int)difficulty;

            AlphaBeta(state, depth, int.MinValue, int.MaxValue, true, out Move bestMove);
            return bestMove;
        }

        private static int AlphaBeta(GameState state, int depth, int alpha, int beta, bool maximizingPlayer,
            out Move bestMove)
        {
            bestMove = new Move();
            var legalMoves = state.GetLegalMoves(state.CurrentPlayer);

            if (depth == 0 || legalMoves.Count == 0)
            {
                return Evaluate(state);
            }

            if (maximizingPlayer)
            {
                int maxEval = int.MinValue;
                foreach (var move in legalMoves)
                {
                    var childState = state.ApplyMove(move);
                    int eval = AlphaBeta(childState, depth - 1, alpha, beta, false, out _);

                    if (eval > maxEval)
                    {
                        maxEval = eval;
                        bestMove = move;
                    }

                    alpha = Math.Max(alpha, eval);
                    if (beta <= alpha) break;
                }

                return maxEval;
            }
            else
            {
                int minEval = int.MaxValue;
                foreach (var move in legalMoves)
                {
                    var childState = state.ApplyMove(move);
                    int eval = AlphaBeta(childState, depth - 1, alpha, beta, true, out _);

                    if (eval < minEval)
                    {
                        minEval = eval;
                        bestMove = move;
                    }

                    beta = Math.Min(beta, eval);
                    if (beta <= alpha) break;
                }

                return minEval;
            }
        }

        private static int Evaluate(GameState state)
        {
            var whiteMoves = state.GetLegalMoves(Player.White).Count;
            var blackMoves = state.GetLegalMoves(Player.Black).Count;
            return blackMoves - whiteMoves;
        }
    }
}