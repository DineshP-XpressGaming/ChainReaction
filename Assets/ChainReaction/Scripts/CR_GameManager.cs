using DG.Tweening;
using FrostyScripts.Fader;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Athena.ChainReaction
{
    public class CR_GameManager : MonoBehaviour
    {
        public static CR_GameManager Instance;

        [SerializeField] private Camera _camera;

        private GameState _state;
        private CommandManager _commandManager;

        [SerializeField] private SceneFader fader;

        //GenerateLevel
        [SerializeField] private GameObject _boardParent;
        [SerializeField] private int _width = 4;
        [SerializeField] private int _height = 4;
        [SerializeField] private GameObject _cellPrefab;
        [SerializeField] private GameObject _boardPrefab;
        [SerializeField] private GameObject _blobPrefab;
        [SerializeField] private float sizeInMeters;
        [SerializeField] private float uiheight;
        private CRGrid _grid;
        //TurnSelect
        [SerializeField] private int _playerCount = 2;
        [SerializeField] PlayerData _playerData;
        [SerializeField] List<Player> _playerList;
        List<Player> _players;
        int _currPlayerIdx = 0;
        private SpriteRenderer _bgSprite;
        //PlayerInput
        [SerializeField] private float _cellInputSize;
        public Cell PreviousCell;

        //Explosion
        private List<Cell> _expList;

        float _travelTime = 0.5f;
        [SerializeField] private GameObject _blobMovePrefab;


        //Win
        private Player _winner;
        [SerializeField] private TMP_Text Player_Text;
        //Debug
        [SerializeField] private TMP_Text State_Text;

        //Audio
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private AudioClip popAudioClip;
        [SerializeField] private AudioClip playBtnAudioClip;

        //bot
        [SerializeField]
        [Range(1, 5)]
        private int botDifficulty = 3; // Default to medium


        private void Awake()
        {
            Instance = this;
            _expList = new List<Cell>();
            _commandManager = new CommandManager();

        }

        private void SetupData(CR_GameData data)
        {
            _width = data.Width;
            _height = data.Height;
            _playerCount = data.PlayerCount;
        }

        private void Start()
        {
            CR_GameData data;
            if (SceneDataStore.Instance != null)
            {
                data = SceneDataStore.Instance.data;
                DebugLogger.Instance.LogKV("Bot Value", SceneDataStore.Instance.data.Level_Bot, Color.green, 15);
                botDifficulty = SceneDataStore.Instance.data.Level_Bot;
            }
            else
            {
                data = new CR_GameData(7, 13, 2, 5);
            }
            SetupData(data);
            _playerList = Instantiate(_playerData).Data;
            ChangeState(GameState.GenerateLevel);
        }



        /*    private void ChangeState(GameState newState)
            {


                _state = newState;
                switch (newState)
                {
                    case GameState.GenerateLevel:
                        SetupPlayers();
                        GenerateGrid();
                        ChangeState(GameState.TurnSelect);
                        break;
                    case GameState.WaitingInput:
                        break;
                    case GameState.Win:
                        ShowWinScreen();
                        break;
                    case GameState.Explosion:
                        ExplosionStateHandler();
                        break;
                    case GameState.TurnSelect:
                        SelectTurn(true);
                        ChangeState(GameState.WaitingInput);
                        break;
                    case GameState.UndoTurn:
                        SelectTurn(false);
                        ChangeState(GameState.WaitingInput);
                        break;
                    default:
                        break;
                }

            }*/

        private void ChangeState(GameState newState)
        {
            _state = newState;
            switch (newState)
            {
                case GameState.GenerateLevel:
                    SetupPlayers();
                    GenerateGrid();
                    ChangeState(GameState.TurnSelect);
                    break;
                case GameState.WaitingInput:
                    break;
                case GameState.Win:
                    ShowWinScreen();
                    break;
                case GameState.Explosion:
                    ExplosionStateHandler();
                    break;
                case GameState.TurnSelect:
                    SelectTurn(true);
                    if (_players[_currPlayerIdx].IsBot)
                        StartCoroutine(BotMoveAfterDelay());
                    else
                        ChangeState(GameState.WaitingInput);
                    break;
                case GameState.UndoTurn:
                    SelectTurn(false);
                    if (_players[_currPlayerIdx].IsBot)
                        StartCoroutine(BotMoveAfterDelay());
                    else
                        ChangeState(GameState.WaitingInput);
                    break;
                default:
                    break;
            }
        }

        IEnumerator BotMoveAfterDelay()
        {
            yield return new WaitForSeconds(0.75f); // Simulated thinking time
            MakeBotMove();
        }

        void MakeBotMove()
        {

            var legalMoves = new List<Cell>();

            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    var cell = _grid._cells[x, y];
                    if (cell.blob == null || cell.blob.Owner == _players[_currPlayerIdx])
                    {
                        legalMoves.Add(cell);
                    }
                }
            }

            if (legalMoves.Count > 0)
            {
                Cell bestMove = null;

                if (botDifficulty < 5)
                {
                    float bestScore = float.MinValue;

                    foreach (var cell in legalMoves)
                    {
                        float score = EvaluateCell(cell);
                        Debug.Log($"[BOT MOVE] Cell ({cell.idx.Item1}, {cell.idx.Item2}) = Score: {score}");

                        if (score > bestScore)
                        {
                            bestScore = score;
                            bestMove = cell;
                        }
                    }

                    Debug.Log($"[BOT PICKED] Cell ({bestMove.idx.Item1}, {bestMove.idx.Item2}) with score: {bestScore}");
                }
                else
                {
                    // Level 5: Minimax-inspired two-step analysis
                    float bestNetScore = float.MinValue;
                    var bot = _players[_currPlayerIdx];
                    var opponent = _players.Find(p => p != bot);

                    foreach (var myMove in legalMoves)
                    {
                        float myScore = EvaluateCell(myMove);

                        // Simulate opponent's best response
                        float worstOpponentScore = float.MinValue;
                        foreach (var oppCell in legalMoves)
                        {
                            float oppScore = EvaluateCellForOpponent(oppCell, opponent);
                            if (oppScore > worstOpponentScore)
                                worstOpponentScore = oppScore;
                        }

                        float netScore = myScore - 0.8f * worstOpponentScore; // weight opponent threat

                        Debug.Log($"[MINIMAX] Move ({myMove.idx.Item1}, {myMove.idx.Item2}) → My: {myScore}, Opp: {worstOpponentScore}, Net: {netScore}");

                        if (netScore > bestNetScore)
                        {
                            bestNetScore = netScore;
                            bestMove = myMove;
                        }
                    }

                    Debug.Log($"[BOT LEVEL 5 PICKED] Cell ({bestMove.idx.Item1}, {bestMove.idx.Item2}) with net score: {bestNetScore}");
                }

                var placeCmd = new PlaceBlobCommand(_players[_currPlayerIdx], _grid, bestMove, true);
                _commandManager.RunCommandAndSave(placeCmd);
                ExpLogic(bestMove);
            }
            else
            {
                ChangeState(GameState.TurnSelect); // fallback in edge case
            }

        }



        float EvaluateCellForOpponent(Cell cell, Player opponent)
        {
            // Temporarily set _currPlayerIdx to simulate
            int backup = _currPlayerIdx;
            _currPlayerIdx = _players.IndexOf(opponent);

            float score = EvaluateCell(cell); // use same scoring

            _currPlayerIdx = backup; // revert
            return score;
        }

        private void ShowWinScreen()
        {
            //WinScreen.SetActive(true);
            Player_Text.SetText(_winner.PName + " Wins!");
            Player_Text.color = _winner.PCol;
        }

        //GenerateLevel
        private void SetupPlayers()
        {
            _players = _playerList.GetRange(0, _playerCount);
            int pid = 0;
            foreach (var plr in _players)
            {
                plr.Id = pid;
                pid++;
            }
            // For demo/testing: Player 1 = Human, Player 2 = Bot
            _players[0].IsBot = false;
            _players[1].IsBot = true;

        }

        private void GenerateGrid()
        {
            _grid = new CRGrid(_width, _height);

            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    var cell = Instantiate(_cellPrefab, new Vector2(x, y), Quaternion.identity, _boardParent.transform).GetComponent<Cell>();
                    cell.transform.position += new Vector3(0.5f, 0.5f, 0f);
                    _grid._cells[x, y] = cell;
                    cell.idx = new Tuple<int, int>(x, y);
                }
            }
            var center = new Vector2((_width / 2f), (_height / 2f));

            var board = Instantiate(_boardPrefab, center, Quaternion.identity, _boardParent.transform).GetComponent<SpriteRenderer>();
            //board.size = new Vector2(_width - 0.1f, _height - 0.3f);
            board.size = new Vector2(_width - 0.1f, _height - 0.1f);
            _bgSprite = board;
            
            _camera.transform.position = new Vector3(center.x, center.y + 0.4f, -10f);

            // --- Adjust camera size to fit grid ---
            Camera cam = _camera.GetComponent<Camera>();

            float screenRatio = (float)Screen.width / ((float)Screen.height - 400f);
            float targetRatio = (float)_width / (float)_height;


            if (screenRatio >= targetRatio)
            {
                // Screen is wider → fit height
                cam.orthographicSize = _height / 2f + 0.5f;
            }
            else
            {
                // Screen is taller → fit width
                float differenceInSize = (targetRatio / screenRatio);
                cam.orthographicSize = (_height / 2f + 0.5f) * differenceInSize;
            }

            cam.orthographicSize = cam.orthographicSize + camPadding;
        }

        [SerializeField] private float camPadding = 2f; // world units margin

        private void FitCameraToGrid(Camera cam, int gridW, int gridH, float pad)
        {
            // effective aspect ratio considering reduced viewport
            float viewportAspect = ((float)Screen.width * cam.rect.width) / ((float)Screen.height * cam.rect.height);

            float sizeForHeight = gridH * 0.5f + pad;
            float sizeForWidth = (gridW * 0.5f + pad) / viewportAspect;

            cam.orthographicSize = Mathf.Max(sizeForHeight, sizeForWidth);
        }

        //TurnSelect & UndoTurn

        void SelectTurn(bool next = true)
        {
            if (!_players[_currPlayerIdx].FirstTurn || !next)
            {
                var plrGrid = PlayersOnGrid();
                var removePlayers = new List<Player>();
                foreach (var plr in _players)
                {
                    if (!plrGrid.Contains(plr))
                        removePlayers.Add(plr);
                }
                var currPlayer = _players[_currPlayerIdx];
                foreach (var plr in removePlayers)
                {
                    _players.Remove(plr);
                }
                _currPlayerIdx = _players.IndexOf(currPlayer);
                if (next)
                {
                    _currPlayerIdx++;
                    _currPlayerIdx %= _players.Count;
                }
                else
                {
                    _currPlayerIdx--;
                    if (_currPlayerIdx < 0)
                        _currPlayerIdx = _players.Count - 1;
                }
            }
            _bgSprite.color = _players[_currPlayerIdx].Mat.color;
            Player_Text.SetText(_players[_currPlayerIdx].PName + "'s Turn");
            Player_Text.color = _players[_currPlayerIdx].PCol;


        }

        //InputState

        private void Update()
        {
            if (_state == GameState.WaitingInput)
            {
                //Input Check
                if (Input.GetMouseButtonDown(0))
                {
                    Vector3 worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
                    HandleInput(worldPosition);
                }
            }
            State_Text.text = _state.ToString();
        }

        void HandleInput(Vector3 pos)
        {
            //Get Cell
            var cell = GetCellContainingPoint(pos);
            if (cell == null)
                return;
            if (cell.blob != null && cell.blob.Owner != _players[_currPlayerIdx])
                return;
            //Command PlaceBlob
            var placeCmd = new PlaceBlobCommand(_players[_currPlayerIdx], _grid, cell, true);
            _commandManager.RunCommandAndSave(placeCmd);
            ExpLogic(cell);
        }

        private void ExpLogic(Cell cell)
        {
            //ExpLogic
            if (CheckForExplodable(cell))
                _expList.Add(cell);

            //GoToExp if _expList has content
            if (_expList.Count != 0)
                ChangeState(GameState.Explosion);
            else
                ChangeState(GameState.TurnSelect);
        }

        Cell GetCellContainingPoint(Vector3 point)
        {//BAD CODE PLEASE OPTIMIZE
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    if (Vector2.Distance(_grid._cells[x, y].Pos, point) <= _cellInputSize)
                        return _grid._cells[x, y];
                }
            }
            return null;
        }

        //ExplosionState

        bool CheckForExplodable(Cell cell)
        {
            var adjacent = _grid.GetAdjacentCells(cell);
            if (cell.blob == null)
                return false;
            return cell.blob.Value >= adjacent.Count;
        }

        void ExplosionStateHandler()
        {
            StartCoroutine(ExplosionHandler());
        }
        IEnumerator ExplosionHandler_Old()
        {
            var wait = false;
            while (_expList.Count != 0)
            {
                //wait = true;

                var newList = new List<Cell>();
                foreach (var cell in _expList)
                {
                    var adjCells = _grid.GetAdjacentCells(cell);
                    RemoveBlobInCell(cell);


                    //DOTween
                    foreach (var item in adjCells)
                    {
                        //Spawn orb pf
                        //create lerp sequence

                    }
                    //execute sequence


                    foreach (var item in adjCells)
                    {
                        var placeCmd = new PlaceBlobCommand(_players[_currPlayerIdx], _grid, item);
                        _commandManager.RunCommand(placeCmd);
                        if (CheckForExplodable(item) && !newList.Contains(item) && !_expList.Contains(item))
                            newList.Add(item);
                    }


                }
                var winner = CheckWinCondition();
                if (winner != null)
                {
                    _winner = winner;
                    ChangeState(GameState.Win);
                }
                yield return new WaitUntil(() => !wait);
                _expList = newList;

            }
            ChangeState(GameState.TurnSelect);
        }
        IEnumerator ExplosionHandler()
        {
            var wait = false;
            while (_expList.Count != 0)
            {

                wait = true;
                var sequence = DOTween.Sequence();
                var movingBlobs = new List<GameObject>();
                var newList = new List<Cell>();
                var adjCellList = new List<Cell>();
                foreach (var cell in _expList)
                {
                    var adjCells = _grid.GetAdjacentCells(cell);
                    RemoveBlobInCell(cell);

                    foreach (var item in adjCells)
                    {
                        GameObject moveBlob = Instantiate(_blobMovePrefab, cell.transform);
                        moveBlob.GetComponent<MeshRenderer>().material = _players[_currPlayerIdx].Mat;
                        movingBlobs.Add(moveBlob);
                        sequence.Insert(0, moveBlob.transform.DOMove(item.Pos, _travelTime));

                        var placeCmd = new PlaceBlobCommand(_players[_currPlayerIdx], _grid, item);
                        _commandManager.AddCommandToQueue(placeCmd);
                        adjCellList.Add(item);
                    }


                }
                sequence.OnComplete(() =>
                {
                    foreach (var item in movingBlobs)
                    {
                        Destroy(item);
                    }
                    _commandManager.RunQueue();
                    foreach (var item in adjCellList)
                    {
                        if (CheckForExplodable(item) && !newList.Contains(item) && !_expList.Contains(item))
                        {
                            newList.Add(item);

                        }
                    }
                    var winner = CheckWinCondition();

                    if (winner != null)
                    {
                        _winner = winner;
                        ChangeState(GameState.Win);
                    }
                    wait = false;

                });
                sequence.Play();
                audioSource.PlayOneShot(popAudioClip);
                yield return new WaitUntil(() => !wait);
                if (_state == GameState.Win)
                {
                    yield break;
                }
                _expList = newList;

            }
            ChangeState(GameState.TurnSelect);
        }

        //WinCheck
        Player CheckWinCondition()
        {
            var plrs = PlayersOnGrid();
            if (plrs.Count == 1)
            {
                Debug.Log("Winner: " + plrs[0].Id);
                return plrs[0];
            }
            return null;

        }
        List<Player> PlayersOnGrid()
        {
            //BAD CODE PLEASE OPTIMISE
            List<Player> plrs = new List<Player>();
            if (_players.FindAll(p => p.FirstTurn == true).Count != 0)
                return _players;
            for (int x = 0; x < _width; x++)
            {
                for (int y = 0; y < _height; y++)
                {
                    if (_grid._cells[x, y].blob != null)
                    {
                        if (!plrs.Contains(_grid._cells[x, y].blob.Owner))
                            plrs.Add(_grid._cells[x, y].blob.Owner);
                    }
                }
            }

            return plrs;
        }
        public Blob CreateBlobInCell(Cell cell, int val = 0)
        {
            if (cell.blob == null)
            {
                var blob = Instantiate(_blobPrefab, cell.transform).GetComponent<Blob>();
                blob.cell = cell;
                blob.Value = val;
                cell.blob = blob;

            }
            return cell.blob;
        }
        public void RemoveBlobInCell(Cell cell)
        {
            Destroy(cell.blob.gameObject);
            cell.blob = null;
        }

        public void UndoMove()
        {//BREAKS IF EXPLODED BEFORE
            if (_winner != null)
                return;
            Debug.Log("Undo");
            if (_commandManager.CanUndo)
            {
                _commandManager.UndoCommand();
                StopAllCoroutines();
                ChangeState(GameState.UndoTurn);
            }
        }
        public void RedoMove()
        {//BROKEN
            Debug.Log("Redo");
            if (_commandManager.CanRedo)
            {
                _commandManager.RedoCommand();
                ExpLogic(PreviousCell);
            }
        }

        public void RestartGame()
        {
            audioSource.PlayOneShot(playBtnAudioClip);
            fader.FadeToScene("CR_Game");
        }

        public void GoToMenu()
        {
            audioSource.PlayOneShot(playBtnAudioClip);
            fader.FadeToScene("CR_Menu");
        }

        #region bot
        /// <summary>
        /// EvaluateCell will  assign a acore to each Cell (Heuristic Function)
        /// 2 for corners, 3 for edges, 4 for center.
        /// | Level | Behavior Summary                              |
        /*| ----- | --------------------------------------------- |
             | 1     | Random safe moves                             |
             | 2     | Prefers corners/edges, avoids center          |
             | 3     | Triggers good explosions                      |
             | 4     | Attacks enemies, sets up chains               |
             | 5     | Avoids traps, acts like an experienced player |*/

        /// </summary>
        /// <param name="cell"></param>
        /// <returns></returns>
        float EvaluateCell(Cell cell)
        {
            float score = 0f;
            var adjacent = _grid.GetAdjacentCells(cell);
            int maxCapacity = adjacent.Count;

            // LEVEL 3+: Explosion setup
            if (botDifficulty >= 3 && cell.blob != null && cell.blob.Value == maxCapacity - 1)
            {
                bool hasEnemyAdjacent = adjacent.Any(adj => adj.blob != null && adj.blob.Owner != _players[_currPlayerIdx]);
                if (hasEnemyAdjacent) score += 4f;
                else score -= 2f;
            }

            // LEVEL 4+: Attack adjacent enemies
            if (botDifficulty >= 4)
            {
                foreach (var adj in adjacent)
                {
                    if (adj.blob != null && adj.blob.Owner != _players[_currPlayerIdx])
                        score += 3f;
                }
            }

            // LEVEL 5: Avoid traps and self-risk
            if (botDifficulty >= 5)
            {
                foreach (var adj in adjacent)
                {
                    int adjCapacity = _grid.GetAdjacentCells(adj).Count;

                    // Penalize dangerous enemy setup nearby
                    if (adj.blob != null && adj.blob.Value >= adjCapacity - 1)
                    {
                        score -= 3f;
                        if (adj.blob.Owner != _players[_currPlayerIdx])
                            score -= 2f;
                    }

                    // Avoid triggering own chain accidentally
                    if (adj.blob != null && adj.blob.Owner == _players[_currPlayerIdx] && adj.blob.Value >= adjCapacity - 1)
                        score -= 4f;
                }
            }

            // LEVEL 2+: Positional logic
            if (botDifficulty >= 2)
            {
                if (_players[_currPlayerIdx].FirstTurn)
                {
                    if (IsCorner(cell)) score += 2f;
                    else if (IsEdge(cell)) score += 1f;
                    else score -= 2f;
                }
                else
                {
                    if (IsCorner(cell)) score += 1f;
                    else if (IsEdge(cell)) score += 0.5f;
                }
            }

            // LEVEL 5: Avoid center when weak
            if (botDifficulty >= 5 && !IsCorner(cell) && !IsEdge(cell))
            {
                int totalBotBlobs = CountBotBlobs(_players[_currPlayerIdx]);
                if (totalBotBlobs < 5)
                    score -= 2f;
            }

            // LEVEL 5: Avoid isolated zones
            if (botDifficulty >= 5 && cell.blob == null && adjacent.All(adj => adj.blob == null))
                score -= 1.5f;

            // LEVEL 5: Simulate chain reaction gains
            if (botDifficulty >= 5)
            {
                int simulatedGain = SimulateChainReactionGain(cell, _players[_currPlayerIdx]);
                score += simulatedGain * 2f;
            }

            // LEVEL 5: Enemy trap detection
            if (botDifficulty >= 5 && EnemyCanExplodeInto(cell, _players[_currPlayerIdx]))
            {
                score -= 6f;
            }

            return score;
        }

        int SimulateChainReactionGain(Cell startCell, Player bot)
        {
            var visited = new HashSet<Cell>();
            var queue = new Queue<Cell>();
            int gain = 0;

            queue.Enqueue(startCell);

            while (queue.Count > 0)
            {
                var cell = queue.Dequeue();
                if (visited.Contains(cell)) continue;
                visited.Add(cell);

                var adjacent = _grid.GetAdjacentCells(cell);
                int capacity = adjacent.Count;

                if (cell.blob != null && cell.blob.Value >= capacity - 1)
                {
                    foreach (var adj in adjacent)
                    {
                        if (adj.blob == null || adj.blob.Owner != bot)
                            gain++;

                        queue.Enqueue(adj);
                    }
                }
            }

            return gain;
        }

        bool EnemyCanExplodeInto(Cell cell, Player bot)
        {
            var adjacent = _grid.GetAdjacentCells(cell);
            foreach (var adj in adjacent)
            {
                int cap = _grid.GetAdjacentCells(adj).Count;
                if (adj.blob != null &&
                    adj.blob.Owner != bot &&
                    adj.blob.Value >= cap - 1)
                {
                    return true;
                }
            }
            return false;
        }

        bool IsCorner(Cell cell)
        {
            var (x, y) = cell.idx;
            return (x == 0 || x == _width - 1) && (y == 0 || y == _height - 1);
        }

        bool IsEdge(Cell cell)
        {
            var (x, y) = cell.idx;
            return (x == 0 || x == _width - 1 || y == 0 || y == _height - 1) && !IsCorner(cell);
        }

        int CountBotBlobs(Player bot)
        {
            int count = 0;
            for (int x = 0; x < _width; x++)
                for (int y = 0; y < _height; y++)
                    if (_grid._cells[x, y].blob?.Owner == bot)
                        count++;
            return count;
        }



        #endregion
    }
    public enum GameState
    {
        GenerateLevel,
        WaitingInput,
        Explosion,
        TurnSelect,
        UndoTurn,
        Win
    }


}