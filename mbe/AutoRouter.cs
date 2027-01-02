using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace mbe
{
	/// <summary>
	/// 自動配線の接続点
	/// </summary>
	class AutoRouteTerminal
	{
		public Point pt;
		public int layerMask;
		public int reach;	//接続点から、接続点を持つ銅箔の縁までの最大の距離

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="pt">接続点の座標</param>
		/// <param name="layerMask">接続できる配線層のビット</param>
		/// <param name="reach">接続点から、接続点を持つ銅箔の縁までの最大の距離</param>
		public AutoRouteTerminal(Point pt, int layerMask, int reach)
		{
			this.pt = pt;
			this.layerMask = layerMask;
			this.reach = reach;
		}
	}

	/// <summary>
	/// 自動配線で引いた線分
	/// </summary>
	class AutoRouteSegment
	{
		public Point p0;
		public Point p1;
		public int layer;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="p0">端点</param>
		/// <param name="p1">端点</param>
		/// <param name="layer">配線層の番号(0:CMP, 1:SOL)</param>
		public AutoRouteSegment(Point p0, Point p1, int layer)
		{
			this.p0 = p0;
			this.p1 = p1;
			this.layer = layer;
		}
	}

	/// <summary>
	/// 自動配線の接続
	/// </summary>
	/// <remarks>
	/// 仮配線が結んでいた接続点を、ネットの島ごとにまとめたもの
	/// </remarks>
	class AutoRouteConnection
	{
		public List<List<AutoRouteTerminal>> islands;	//島ごとの、仮配線が結んでいた接続点
		public List<int> islandIndex;					//islandsの各要素に対応するネットの島の番号

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AutoRouteConnection()
		{
			islands = new List<List<AutoRouteTerminal>>();
			islandIndex = new List<int>();
		}
	}

	/// <summary>
	/// 自動配線の対象のネット
	/// </summary>
	class AutoRouteNet
	{
		public int id;
		public int width;
		public List<List<AutoRouteTerminal>> islands;
		public List<AutoRouteConnection> connections;	//空のときはネット全体を配線する
		public List<AutoRouteShape> originalShapes;
		public bool routed;
		public List<AutoRouteSegment> segments;
		public List<Point> vias;
		public List<AutoRouteShape> routedShapes;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="id">ネット番号</param>
		/// <param name="width">配線の線幅</param>
		public AutoRouteNet(int id, int width)
		{
			this.id = id;
			this.width = width;
			islands = new List<List<AutoRouteTerminal>>();
			connections = new List<AutoRouteConnection>();
			originalShapes = new List<AutoRouteShape>();
			routed = false;
			segments = new List<AutoRouteSegment>();
			vias = new List<Point>();
			routedShapes = new List<AutoRouteShape>();
		}
	}

	/// <summary>
	/// 自動配線の実行結果
	/// </summary>
	enum AutoRouteStatus
	{
		NoError,
		GridTooFine,
		InvalidGrid
	}

	/// <summary>
	/// グリッド上の迷路探索(A*)による自動配線
	/// </summary>
	/// <remarks>
	/// ネットごとに、固定の銅箔のかたまり(島)どうしを1つずつ配線でつなぐ。
	/// ネットに接続が指定されているときは、接続ごとに、仮配線が結んでいた接続点どうしをつなぐ。
	/// 配線できなかったネットは、邪魔になっているネットの配線を引き剥がして再配線する。
	/// ビアを使うときは、格子点にビアを置いて表裏の層を切り替える。
	/// </remarks>
	class AutoRouter
	{
		/// <summary>
		/// 配線層ごとのグリッドの格子点の上限
		/// </summary>
		public const int MAX_GRID_NODES = 250000;

		/// <summary>
		/// 1つのネットを引き剥がせる回数の上限
		/// </summary>
		public const int MAX_RIPUP_PER_NET = 3;

		/// <summary>
		/// ビアのコストの、グリッド間隔に対する倍率
		/// </summary>
		/// <remarks>
		/// ビアを1つ追加するのは、この倍率のグリッド間隔だけ配線を延ばすのと同じとみなす
		/// </remarks>
		public const int VIA_COST_FACTOR = 10;

		/// <summary>
		/// 引き出し線を引く格子点を探す範囲の、接続点から各方向への格子の数の上限
		/// </summary>
		public const int MAX_ESCAPE_CELLS = 8;

		private const int LAYER_COUNT = 2;
		private const int DIR_COUNT = 9;
		private const int DIR_NONE = 8;

		private static readonly int[] dirX = { 1, 1, 0, -1, -1, -1, 0, 1 };
		private static readonly int[] dirY = { 0, 1, 1, 1, 0, -1, -1, -1 };

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="area">配線する範囲</param>
		/// <param name="gridOrigin">グリッドの原点</param>
		/// <param name="pitchX">グリッドの水平方向の間隔</param>
		/// <param name="pitchY">グリッドの垂直方向の間隔</param>
		/// <param name="clearance">配線と他の銅箔との間隔</param>
		/// <param name="allow45">45度の配線を使うときtrue</param>
		/// <param name="layerMask">配線に使う層のビット</param>
		/// <param name="viaPad">追加するビアのパッド径。ビアを追加しないときは0</param>
		public AutoRouter(MbeRect area, Point gridOrigin, int pitchX, int pitchY, int clearance, bool allow45, int layerMask, int viaPad)
		{
			this.clearance = clearance;
			this.allow45 = allow45;
			this.layerMask = layerMask;
			this.viaPad = viaPad;
			useVia = (viaPad > 0 && layerMask == (1 << LAYER_COUNT) - 1);
			this.pitchX = pitchX;
			this.pitchY = pitchY;
			nets = new List<AutoRouteNet>();
			status = AutoRouteStatus.NoError;

			if (pitchX <= 0 || pitchY <= 0) {
				status = AutoRouteStatus.InvalidGrid;
				return;
			}
			ixMin = (long)Math.Ceiling(((double)area.L - gridOrigin.X) / pitchX);
			iyMin = (long)Math.Ceiling(((double)area.B - gridOrigin.Y) / pitchY);
			long ixMax = (long)Math.Floor(((double)area.R - gridOrigin.X) / pitchX);
			long iyMax = (long)Math.Floor(((double)area.T - gridOrigin.Y) / pitchY);
			long lnx = ixMax - ixMin + 1;
			long lny = iyMax - iyMin + 1;
			if (lnx < 1 || lny < 1) {
				status = AutoRouteStatus.InvalidGrid;
				return;
			}
			if (lnx * lny > MAX_GRID_NODES) {
				status = AutoRouteStatus.GridTooFine;
				return;
			}
			nx = (int)lnx;
			ny = (int)lny;
			originX = gridOrigin.X;
			originY = gridOrigin.Y;

			int bucketSize = Math.Max(Math.Max(pitchX, pitchY) * 4, 20000);
			obstacles = new AutoRouteObstacleMap(area, bucketSize);

			stepLen = new double[8];
			double diag = Math.Sqrt((double)pitchX * pitchX + (double)pitchY * pitchY);
			for (int d = 0; d < 8; d++) {
				if (dirX[d] != 0 && dirY[d] != 0) {
					stepLen[d] = diag;
				} else if (dirX[d] != 0) {
					stepLen[d] = pitchX;
				} else {
					stepLen[d] = pitchY;
				}
			}
			bendCost = Math.Min(pitchX, pitchY) * 0.5;
			viaCost = (double)Math.Max(pitchX, pitchY) * VIA_COST_FACTOR;

			int nodeLayerCount = nx * ny * LAYER_COUNT;
			int stateCount = nodeLayerCount * DIR_COUNT;
			gScore = new double[stateCount];
			parent = new int[stateCount];
			gStamp = new int[stateCount];
			closedStamp = new int[stateCount];
			edgeStamp = new int[nodeLayerCount];
			edgeValue = new byte[nodeLayerCount * 8];
			viaStamp = new int[nx * ny];
			viaValue = new byte[nx * ny];
			searchStamp = 0;
			heap = new AutoRouteHeap();
			goalList = new List<GoalCandidate>();
			targetMap = new Dictionary<int, List<TargetInfo>>();
			targetPoints = new List<Point>();
			sourceEscape = new Dictionary<int, EscapeRoute>();
		}

		/// <summary>
		/// 初期化の結果の取得
		/// </summary>
		public AutoRouteStatus Status
		{
			get { return status; }
		}

		/// <summary>
		/// 配線対象のネットの取得
		/// </summary>
		public List<AutoRouteNet> Nets
		{
			get { return nets; }
		}

		/// <summary>
		/// 配線対象外の障害物の追加
		/// </summary>
		/// <param name="shape">追加する図形</param>
		public void AddStaticShape(AutoRouteShape shape)
		{
			if (obstacles == null) return;
			shape.source = AutoRouteShapeSource.Static;
			obstacles.Add(shape);
		}

		/// <summary>
		/// 配線対象のネットの追加
		/// </summary>
		/// <param name="net">追加するネット</param>
		public void AddNet(AutoRouteNet net)
		{
			nets.Add(net);
		}

		/// <summary>
		/// 自動配線の実行
		/// </summary>
		/// <remarks>
		/// 配線できたネットは routed が true になり、segments に配線、vias にビアの位置が入る
		/// </remarks>
		public void Route()
		{
			if (status != AutoRouteStatus.NoError) return;

			List<AutoRouteNet> order = new List<AutoRouteNet>(nets);
			order.Sort(CompareNetSize);

			Dictionary<int, int> ripCount = new Dictionary<int, int>();
			Queue<AutoRouteNet> queue = new Queue<AutoRouteNet>();
			foreach (AutoRouteNet net in order) {
				ripCount[net.id] = 0;
				queue.Enqueue(net);
			}
			Dictionary<int, AutoRouteNet> netById = new Dictionary<int, AutoRouteNet>();
			foreach (AutoRouteNet net in nets) {
				netById[net.id] = net;
			}

			int iterationLimit = nets.Count * (MAX_RIPUP_PER_NET + 2);
			int iteration = 0;
			while (queue.Count > 0 && iteration < iterationLimit) {
				iteration++;
				AutoRouteNet net = queue.Dequeue();
				if (RouteNet(net, (int)(AutoRouteShapeSource.Static | AutoRouteShapeSource.Routed))) {
					net.routed = true;
					continue;
				}

				//他のネットの配線を無視して経路を探し、邪魔になっているネットを引き剥がす
				if (!RouteNet(net, (int)AutoRouteShapeSource.Static)) continue;
				HashSet<int> conflicts = new HashSet<int>();
				foreach (AutoRouteShape shape in net.routedShapes) {
					obstacles.CollectConflicts(shape.p0, shape.p1, shape.width, shape.layerMask, net.id, clearance,
											   (int)AutoRouteShapeSource.Routed, conflicts);
				}
				bool canRipUp = true;
				foreach (int id in conflicts) {
					if (!netById.ContainsKey(id) || ripCount[id] >= MAX_RIPUP_PER_NET) {
						canRipUp = false;
						break;
					}
				}
				if (!canRipUp) {
					RipUp(net);
					continue;
				}
				foreach (int id in conflicts) {
					AutoRouteNet ripNet = netById[id];
					RipUp(ripNet);
					ripCount[id]++;
					queue.Enqueue(ripNet);
				}
				net.routed = true;
			}
			foreach (AutoRouteNet net in queue) {
				RipUp(net);
			}

			RevertConflictingNets();
		}

		/// <summary>
		/// 配線できなかったネットの元の配線と干渉するネットを、配線できなかったものとして戻す
		/// </summary>
		/// <remarks>
		/// 配線できなかったネットは元の配線を残すため、それと間隔が確保されない配線は採用しない
		/// </remarks>
		private void RevertConflictingNets()
		{
			List<AutoRouteNet> restoreList = new List<AutoRouteNet>();
			foreach (AutoRouteNet net in nets) {
				if (!net.routed) restoreList.Add(net);
			}
			while (restoreList.Count > 0) {
				foreach (AutoRouteNet net in restoreList) {
					foreach (AutoRouteShape shape in net.originalShapes) {
						shape.source = AutoRouteShapeSource.Restored;
						obstacles.Add(shape);
					}
				}
				restoreList.Clear();
				foreach (AutoRouteNet net in nets) {
					if (!net.routed) continue;
					bool conflict = false;
					foreach (AutoRouteShape shape in net.routedShapes) {
						if (!obstacles.IsClear(shape.p0, shape.p1, shape.width, shape.layerMask, net.id, clearance,
											   (int)AutoRouteShapeSource.Restored, false, null)) {
							conflict = true;
							break;
						}
					}
					if (conflict) {
						RipUp(net);
						restoreList.Add(net);
					}
				}
			}
		}

		/// <summary>
		/// ネットの大きさを比較した結果を返す
		/// </summary>
		/// <param name="net1">比較するネット</param>
		/// <param name="net2">比較するネット</param>
		/// <returns>接続点の外接矩形の半周長が小さいほうを前にする比較結果を返す</returns>
		private static int CompareNetSize(AutoRouteNet net1, AutoRouteNet net2)
		{
			int result = HalfPerimeter(net1).CompareTo(HalfPerimeter(net2));
			if (result != 0) return result;
			return net1.id.CompareTo(net2.id);
		}

		/// <summary>
		/// ネットの接続点の外接矩形の半周長を返す
		/// </summary>
		/// <param name="net">ネット</param>
		/// <returns>外接矩形の幅と高さの和を返す</returns>
		private static long HalfPerimeter(AutoRouteNet net)
		{
			long l = long.MaxValue;
			long r = long.MinValue;
			long b = long.MaxValue;
			long t = long.MinValue;
			foreach (List<AutoRouteTerminal> island in net.islands) {
				foreach (AutoRouteTerminal term in island) {
					l = Math.Min(l, term.pt.X);
					r = Math.Max(r, term.pt.X);
					b = Math.Min(b, term.pt.Y);
					t = Math.Max(t, term.pt.Y);
				}
			}
			if (l > r) return 0;
			return (r - l) + (t - b);
		}

		/// <summary>
		/// ネットの配線を取り除く
		/// </summary>
		/// <param name="net">配線を取り除くネット</param>
		private void RipUp(AutoRouteNet net)
		{
			foreach (AutoRouteShape shape in net.routedShapes) {
				obstacles.Remove(shape);
			}
			net.routedShapes.Clear();
			net.segments.Clear();
			net.vias.Clear();
			net.routed = false;
		}

		/// <summary>
		/// 1つのネットの配線
		/// </summary>
		/// <param name="net">配線するネット</param>
		/// <param name="sourceMask">障害物とする図形の由来</param>
		/// <returns>すべての島(接続ごとに配線するときはすべての接続)をつなげたときtrueを返す</returns>
		/// <remarks>
		/// 配線できなかったときは、途中まで引いた配線を取り除く
		/// </remarks>
		private bool RouteNet(AutoRouteNet net, int sourceMask)
		{
			RipUp(net);
			if (net.connections.Count == 0) {
				currentScope = null;
				if (!RouteIslands(net, net.islands, -1, sourceMask)) {
					RipUp(net);
					return false;
				}
				net.segments = SplitAtJunctions(net.segments, net.vias, net.islands);
				return true;
			}

			List<AutoRouteSegment> result = new List<AutoRouteSegment>();
			for (int i = 0; i < net.connections.Count; i++) {
				AutoRouteConnection conn = net.connections[i];
				currentScope = CreateScope(net, conn, i);
				int segmentStart = net.segments.Count;
				int viaStart = net.vias.Count;
				bool routed = RouteIslands(net, conn.islands, i, sourceMask);
				currentScope = null;
				if (!routed) {
					RipUp(net);
					return false;
				}
				//接続ごとに分割し、ほかの接続の配線との交点では接続しない
				result.AddRange(SplitAtJunctions(net.segments.GetRange(segmentStart, net.segments.Count - segmentStart),
												 net.vias.GetRange(viaStart, net.vias.Count - viaStart), conn.islands));
			}
			net.segments = result;
			return true;
		}

		/// <summary>
		/// 配線中の接続の情報を返す
		/// </summary>
		/// <param name="net">配線するネット</param>
		/// <param name="conn">配線する接続</param>
		/// <param name="connection">接続の番号</param>
		/// <returns>接続が結ぶ島と接続点を設定した情報を返す</returns>
		private static AutoRouteConnectionScope CreateScope(AutoRouteNet net, AutoRouteConnection conn, int connection)
		{
			AutoRouteConnectionScope scope = new AutoRouteConnectionScope(net.islands.Count, connection);
			foreach (int index in conn.islandIndex) {
				scope.passableIsland[index] = true;
			}
			foreach (List<AutoRouteTerminal> island in conn.islands) {
				foreach (AutoRouteTerminal term in island) {
					scope.terminalPoints.Add(term.pt);
				}
			}
			return scope;
		}

		/// <summary>
		/// 島どうしを1つずつ配線でつなぐ
		/// </summary>
		/// <param name="net">配線するネット</param>
		/// <param name="islands">島ごとの接続点</param>
		/// <param name="connection">配線する接続の番号。接続ごとに配線しないときは-1</param>
		/// <param name="sourceMask">障害物とする図形の由来</param>
		/// <returns>すべての島をつなげたときtrueを返す</returns>
		private bool RouteIslands(AutoRouteNet net, List<List<AutoRouteTerminal>> islands, int connection, int sourceMask)
		{
			int islandCount = islands.Count;
			if (islandCount == 0) return true;
			bool[] connected = new bool[islandCount];
			connected[0] = true;
			HashSet<int> treeNodes = new HashSet<int>();
			for (int count = 1; count < islandCount; count++) {
				List<PathVertex> path;
				int island;
				if (!SearchConnection(net, islands, connected, treeNodes, sourceMask, out path, out island)) return false;
				CommitPath(net, path, treeNodes, connection);
				connected[island] = true;
			}
			return true;
		}

		/// <summary>
		/// 探索経路の頂点
		/// </summary>
		private struct PathVertex
		{
			public Point pt;
			public int layer;
			public int nodeLayer;	//グリッドの格子点でないときは-1

			/// <summary>
			/// コンストラクタ
			/// </summary>
			/// <param name="pt">頂点の座標</param>
			/// <param name="layer">配線層の番号</param>
			/// <param name="nodeLayer">格子点と配線層の番号。格子点でないときは-1</param>
			public PathVertex(Point pt, int layer, int nodeLayer)
			{
				this.pt = pt;
				this.layer = layer;
				this.nodeLayer = nodeLayer;
			}
		}

		/// <summary>
		/// 接続点と格子点を結ぶ引き出し線
		/// </summary>
		/// <remarks>
		/// 引き出し線は、水平、垂直、45度の1本の線分か、1回だけ曲がる2本の線分
		/// </remarks>
		private struct EscapeRoute
		{
			public bool used;		//接続点が格子点の上になく、引き出し線が必要なときtrue
			public Point terminal;
			public bool hasBend;
			public Point bend;
			public int dir;			//格子点に入る線分の、接続点の側から格子点へ向かう方向
		}

		/// <summary>
		/// 探索の目的地の情報
		/// </summary>
		private struct TargetInfo
		{
			public int island;
			public double extra;
			public EscapeRoute escape;
		}

		/// <summary>
		/// 探索の目的地に到達した候補
		/// </summary>
		private struct GoalCandidate
		{
			public int state;
			public TargetInfo target;
		}

		/// <summary>
		/// つながっている島から、つながっていない島のいずれかまでの経路の探索
		/// </summary>
		/// <param name="net">配線するネット</param>
		/// <param name="islands">島ごとの接続点</param>
		/// <param name="connected">島ごとの接続状態</param>
		/// <param name="treeNodes">このネットの配線が通る格子点</param>
		/// <param name="sourceMask">障害物とする図形の由来</param>
		/// <param name="path">見つけた経路</param>
		/// <param name="island">経路の終点の島の番号</param>
		/// <returns>経路が見つかったときtrueを返す</returns>
		private bool SearchConnection(AutoRouteNet net, List<List<AutoRouteTerminal>> islands, bool[] connected, HashSet<int> treeNodes,
									  int sourceMask, out List<PathVertex> path, out int island)
		{
			path = null;
			island = -1;
			searchStamp++;
			heap.Clear();
			goalList.Clear();
			targetMap.Clear();
			targetPoints.Clear();
			sourceEscape.Clear();
			currentNet = net;
			currentSourceMask = sourceMask;

			for (int i = 0; i < islands.Count; i++) {
				if (connected[i]) continue;
				foreach (AutoRouteTerminal term in islands[i]) {
					targetPoints.Add(term.pt);
					ForEachEntry(term, delegate(int nodeLayer, double cost, EscapeRoute escape) {
						AddTarget(nodeLayer, i, cost, escape);
					});
				}
			}
			if (targetMap.Count == 0) return false;

			foreach (int nodeLayer in treeNodes) {
				PushSource(nodeLayer, 0, new EscapeRoute());
			}
			for (int i = 0; i < islands.Count; i++) {
				if (!connected[i]) continue;
				foreach (AutoRouteTerminal term in islands[i]) {
					ForEachEntry(term, delegate(int nodeLayer, double cost, EscapeRoute escape) {
						PushSource(nodeLayer, cost, escape);
					});
				}
			}

			while (heap.Count > 0) {
				int state = heap.Pop();
				if (state < 0) {
					GoalCandidate goal = goalList[-state - 1];
					path = BuildPath(goal);
					island = goal.target.island;
					return true;
				}
				if (closedStamp[state] == searchStamp) continue;
				closedStamp[state] = searchStamp;
				double g = gScore[state];
				int nodeLayer = state / DIR_COUNT;
				int dir = state % DIR_COUNT;
				int node = nodeLayer / LAYER_COUNT;
				int layer = nodeLayer % LAYER_COUNT;

				List<TargetInfo> targets;
				if (targetMap.TryGetValue(nodeLayer, out targets)) {
					foreach (TargetInfo target in targets) {
						int targetTurn = 0;
						if (dir != DIR_NONE && target.escape.used) {
							//格子点から接続点へ向かう引き出し線が、到達した向きから鋭く曲がらないようにする
							targetTurn = TurnCount(dir, (target.escape.dir + 4) % 8);
							if (targetTurn > 2) continue;
						}
						GoalCandidate goal;
						goal.state = state;
						goal.target = target;
						goalList.Add(goal);
						heap.Push(-goalList.Count, g + target.extra + bendCost * targetTurn, 0);
					}
				}

				int ix = node % nx;
				int iy = node / nx;
				for (int nd = 0; nd < 8; nd++) {
					if (!allow45 && (nd % 2) != 0) continue;
					int turn = 0;
					if (dir != DIR_NONE) {
						turn = TurnCount(dir, nd);
						if (turn > 2) continue;
					}
					int jx = ix + dirX[nd];
					int jy = iy + dirY[nd];
					if (jx < 0 || jx >= nx || jy < 0 || jy >= ny) continue;
					if (!IsEdgeClear(nodeLayer, nd)) continue;
					int nextNodeLayer = (jy * nx + jx) * LAYER_COUNT + layer;
					double cost = g + stepLen[nd] + bendCost * turn;
					Relax(nextNodeLayer * DIR_COUNT + nd, cost, state);
				}
				if (useVia && IsViaClear(node)) {
					int otherNodeLayer = node * LAYER_COUNT + (LAYER_COUNT - 1 - layer);
					Relax(otherNodeLayer * DIR_COUNT + DIR_NONE, g + viaCost, state);
				}
			}
			return false;
		}

		/// <summary>
		/// 接続点から格子点へ入るときの処理
		/// </summary>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <param name="cost">接続点から格子点までの引き出し線のコスト</param>
		/// <param name="escape">接続点から格子点までの引き出し線</param>
		private delegate void EntryHandler(int nodeLayer, double cost, EscapeRoute escape);

		/// <summary>
		/// 接続点から入ることのできる格子点ごとの処理
		/// </summary>
		/// <param name="term">接続点</param>
		/// <param name="handler">格子点ごとに呼び出す処理</param>
		/// <remarks>
		/// 接続点が格子点の上にあるときはその格子点、そうでないときは引き出し線を引ける周囲の格子点が対象。
		/// 周囲の範囲は、接続点を持つ銅箔の縁から配線の線幅の半分と間隔だけ離れた位置まで届くように広げる
		/// </remarks>
		private void ForEachEntry(AutoRouteTerminal term, EntryHandler handler)
		{
			double reach = term.reach + currentNet.width / 2.0 + clearance;
			int kx = EscapeCells(reach, pitchX);
			int ky = EscapeCells(reach, pitchY);
			for (int layer = 0; layer < LAYER_COUNT; layer++) {
				int bit = 1 << layer;
				if ((term.layerMask & bit & layerMask) == 0) continue;
				long fx = (long)term.pt.X - originX;
				long fy = (long)term.pt.Y - originY;
				if (fx % pitchX == 0 && fy % pitchY == 0) {
					long ix = fx / pitchX - ixMin;
					long iy = fy / pitchY - iyMin;
					if (ix >= 0 && ix < nx && iy >= 0 && iy < ny) {
						handler(((int)iy * nx + (int)ix) * LAYER_COUNT + layer, 0, new EscapeRoute());
					}
					continue;
				}
				long cx = FloorDiv(fx, pitchX) - ixMin;
				long cy = FloorDiv(fy, pitchY) - iyMin;
				for (long iy = cy - ky + 1; iy <= cy + ky; iy++) {
					if (iy < 0 || iy >= ny) continue;
					for (long ix = cx - kx + 1; ix <= cx + kx; ix++) {
						if (ix < 0 || ix >= nx) continue;
						int node = (int)iy * nx + (int)ix;
						ForEachEscape(term.pt, NodePoint(node), bit, node * LAYER_COUNT + layer, handler);
					}
				}
			}
		}

		/// <summary>
		/// 引き出し線を引く格子点を探す範囲の、接続点から各方向への格子の数を返す
		/// </summary>
		/// <param name="reach">引き出し線が届く必要のある、接続点からの距離</param>
		/// <param name="pitch">グリッドの間隔</param>
		/// <returns>2以上MAX_ESCAPE_CELLS以下の格子の数を返す</returns>
		private static int EscapeCells(double reach, int pitch)
		{
			double cells = Math.Ceiling(reach / pitch) + 1;
			if (cells > MAX_ESCAPE_CELLS) return MAX_ESCAPE_CELLS;
			if (cells < 2) return 2;
			return (int)cells;
		}

		/// <summary>
		/// 接続点から格子点へ引ける引き出し線ごとの処理
		/// </summary>
		/// <param name="terminal">接続点の座標</param>
		/// <param name="nodePt">格子点の座標</param>
		/// <param name="bit">配線層のビット</param>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <param name="handler">引き出し線ごとに呼び出す処理</param>
		/// <remarks>
		/// 引き出し線は水平、垂直、45度(45度の配線を使うとき)の線分だけで作る。
		/// 1本の線分で結べないときは、45度(45度の配線を使わないときは90度)曲がる2本の線分で結ぶ
		/// </remarks>
		private void ForEachEscape(Point terminal, Point nodePt, int bit, int nodeLayer, EntryHandler handler)
		{
			long dx = (long)nodePt.X - terminal.X;
			long dy = (long)nodePt.Y - terminal.Y;
			long adx = Math.Abs(dx);
			long ady = Math.Abs(dy);
			EscapeRoute escape = new EscapeRoute();
			escape.used = true;
			escape.terminal = terminal;
			if (dx == 0 || dy == 0 || (allow45 && adx == ady)) {
				if (!IsEscapeClear(terminal, nodePt, bit)) return;
				escape.dir = DirOf(terminal, nodePt);
				handler(nodeLayer, AutoRouteGeom.Dist(terminal, nodePt), escape);
				return;
			}

			Point[] bends;
			if (allow45) {
				long m = Math.Min(adx, ady);
				int sx = Math.Sign(dx);
				int sy = Math.Sign(dy);
				Point diagonalFirst = new Point((int)(terminal.X + sx * m), (int)(terminal.Y + sy * m));
				Point straightFirst;
				if (adx > ady) {
					straightFirst = new Point((int)(nodePt.X - sx * m), terminal.Y);
				} else {
					straightFirst = new Point(terminal.X, (int)(nodePt.Y - sy * m));
				}
				bends = new Point[] { diagonalFirst, straightFirst };
			} else {
				bends = new Point[] { new Point(nodePt.X, terminal.Y), new Point(terminal.X, nodePt.Y) };
			}
			foreach (Point bend in bends) {
				if (!IsEscapeClear(terminal, bend, bit) || !IsEscapeClear(bend, nodePt, bit)) continue;
				int firstDir = DirOf(terminal, bend);
				escape.hasBend = true;
				escape.bend = bend;
				escape.dir = DirOf(bend, nodePt);
				double cost = AutoRouteGeom.Dist(terminal, bend) + AutoRouteGeom.Dist(bend, nodePt) + bendCost * TurnCount(firstDir, escape.dir);
				handler(nodeLayer, cost, escape);
			}
		}

		/// <summary>
		/// 引き出し線の線分を引けるかどうかを返す
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="bit">配線層のビット</param>
		/// <returns>間隔を確保して線分を引けるときtrueを返す</returns>
		private bool IsEscapeClear(Point a, Point b, int bit)
		{
			return obstacles.IsClear(a, b, currentNet.width, bit, currentNet.id, clearance, currentSourceMask, false, currentScope);
		}

		/// <summary>
		/// 線分の方向を返す
		/// </summary>
		/// <param name="a">線分の始点</param>
		/// <param name="b">線分の終点</param>
		/// <returns>aからbへ向かう方向の番号(dirX、dirYの添字)を返す</returns>
		/// <remarks>
		/// 水平、垂直、斜めのいずれかの線分であること
		/// </remarks>
		private static int DirOf(Point a, Point b)
		{
			int sx = Math.Sign(b.X - a.X);
			int sy = Math.Sign(b.Y - a.Y);
			for (int d = 0; d < 8; d++) {
				if (dirX[d] == sx && dirY[d] == sy) return d;
			}
			return DIR_NONE;
		}

		/// <summary>
		/// 2つの方向の間の曲がりの大きさを返す
		/// </summary>
		/// <param name="from">曲がる前の方向</param>
		/// <param name="to">曲がった後の方向</param>
		/// <returns>曲がる角度を45度単位で表した0から4までの値を返す</returns>
		private static int TurnCount(int from, int to)
		{
			int turn = Math.Abs(to - from);
			if (turn > 4) turn = 8 - turn;
			return turn;
		}

		/// <summary>
		/// 探索の目的地の追加
		/// </summary>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <param name="island">接続点の島の番号</param>
		/// <param name="cost">格子点から接続点までの引き出し線のコスト</param>
		/// <param name="escape">格子点から接続点までの引き出し線</param>
		/// <remarks>
		/// 1つの格子点に、格子点から出る方向の異なる引き出し線をそれぞれ登録する
		/// </remarks>
		private void AddTarget(int nodeLayer, int island, double cost, EscapeRoute escape)
		{
			TargetInfo info;
			info.island = island;
			info.extra = cost;
			info.escape = escape;
			List<TargetInfo> targets;
			if (!targetMap.TryGetValue(nodeLayer, out targets)) {
				targets = new List<TargetInfo>();
				targetMap[nodeLayer] = targets;
			}
			int dir = EntryDir(escape);
			for (int i = 0; i < targets.Count; i++) {
				if (EntryDir(targets[i].escape) != dir) continue;
				if (targets[i].extra > cost) {
					targets[i] = info;
				}
				return;
			}
			targets.Add(info);
		}

		/// <summary>
		/// 引き出し線が格子点に入る方向を返す
		/// </summary>
		/// <param name="escape">引き出し線</param>
		/// <returns>引き出し線が格子点に入る方向を返す。引き出し線がないときはDIR_NONEを返す</returns>
		private static int EntryDir(EscapeRoute escape)
		{
			return escape.used ? escape.dir : DIR_NONE;
		}

		/// <summary>
		/// 探索の始点の追加
		/// </summary>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <param name="cost">始点までのコスト</param>
		/// <param name="escape">接続点から格子点までの引き出し線</param>
		/// <remarks>
		/// 引き出し線があるときは、引き出し線が格子点に入る方向から探索を始める
		/// </remarks>
		private void PushSource(int nodeLayer, double cost, EscapeRoute escape)
		{
			int state = nodeLayer * DIR_COUNT + EntryDir(escape);
			if (gStamp[state] == searchStamp && gScore[state] <= cost) return;
			gStamp[state] = searchStamp;
			gScore[state] = cost;
			parent[state] = -1;
			if (escape.used) {
				sourceEscape[state] = escape;
			} else {
				sourceEscape.Remove(state);
			}
			heap.Push(state, cost + Heuristic(nodeLayer), 0);
		}

		/// <summary>
		/// 探索の状態の更新
		/// </summary>
		/// <param name="state">更新する状態</param>
		/// <param name="cost">始点からの長さ</param>
		/// <param name="from">直前の状態</param>
		private void Relax(int state, double cost, int from)
		{
			if (closedStamp[state] == searchStamp) return;
			if (gStamp[state] == searchStamp && gScore[state] <= cost) return;
			gStamp[state] = searchStamp;
			gScore[state] = cost;
			parent[state] = from;
			sourceEscape.Remove(state);
			double h = Heuristic(state / DIR_COUNT);
			heap.Push(state, cost + h, h);
		}

		/// <summary>
		/// 目的地までの長さの見積もりを返す
		/// </summary>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <returns>最も近い目的の接続点までの直線距離を返す</returns>
		private double Heuristic(int nodeLayer)
		{
			Point pt = NodePoint(nodeLayer / LAYER_COUNT);
			double min = double.MaxValue;
			foreach (Point target in targetPoints) {
				double d = AutoRouteGeom.Dist(pt, target);
				if (d < min) min = d;
			}
			return min;
		}

		/// <summary>
		/// 格子点から隣の格子点へ配線を引けるかどうかを返す
		/// </summary>
		/// <param name="nodeLayer">格子点と配線層の番号</param>
		/// <param name="dir">隣の格子点の方向</param>
		/// <returns>間隔を確保して配線を引けるときtrueを返す</returns>
		private bool IsEdgeClear(int nodeLayer, int dir)
		{
			if (edgeStamp[nodeLayer] != searchStamp) {
				edgeStamp[nodeLayer] = searchStamp;
				for (int d = 0; d < 8; d++) {
					edgeValue[nodeLayer * 8 + d] = 0;
				}
			}
			byte value = edgeValue[nodeLayer * 8 + dir];
			if (value == 0) {
				int node = nodeLayer / LAYER_COUNT;
				int layer = nodeLayer % LAYER_COUNT;
				Point a = NodePoint(node);
				Point b = new Point(a.X + dirX[dir] * pitchX, a.Y + dirY[dir] * pitchY);
				bool clear = obstacles.IsClear(a, b, currentNet.width, 1 << layer, currentNet.id, clearance, currentSourceMask, false, currentScope);
				value = (byte)(clear ? 1 : 2);
				edgeValue[nodeLayer * 8 + dir] = value;
			}
			return value == 1;
		}

		/// <summary>
		/// 格子点にビアを置けるかどうかを返す
		/// </summary>
		/// <param name="node">格子点の番号</param>
		/// <returns>両面で間隔を確保してビアを置けるときtrueを返す</returns>
		/// <remarks>
		/// 同じネットのパッドなど、配線対象外の銅箔とも間隔を確保する
		/// </remarks>
		private bool IsViaClear(int node)
		{
			if (viaStamp[node] != searchStamp) {
				viaStamp[node] = searchStamp;
				Point pt = NodePoint(node);
				bool clear = obstacles.IsClear(pt, pt, viaPad, (1 << LAYER_COUNT) - 1, currentNet.id, clearance, currentSourceMask, true, currentScope);
				viaValue[node] = (byte)(clear ? 1 : 2);
			}
			return viaValue[node] == 1;
		}

		/// <summary>
		/// 目的地から始点までたどった経路を返す
		/// </summary>
		/// <param name="goal">目的地に到達した候補</param>
		/// <returns>始点から目的地までの頂点の並びを返す</returns>
		private List<PathVertex> BuildPath(GoalCandidate goal)
		{
			List<int> states = new List<int>();
			int state = goal.state;
			while (state >= 0) {
				states.Add(state);
				state = parent[state];
			}
			states.Reverse();

			List<PathVertex> path = new List<PathVertex>();
			EscapeRoute sourceRoute;
			int firstNodeLayer = states[0] / DIR_COUNT;
			if (sourceEscape.TryGetValue(states[0], out sourceRoute)) {
				path.Add(new PathVertex(sourceRoute.terminal, firstNodeLayer % LAYER_COUNT, -1));
				if (sourceRoute.hasBend) {
					path.Add(new PathVertex(sourceRoute.bend, firstNodeLayer % LAYER_COUNT, -1));
				}
			}
			foreach (int s in states) {
				int nodeLayer = s / DIR_COUNT;
				path.Add(new PathVertex(NodePoint(nodeLayer / LAYER_COUNT), nodeLayer % LAYER_COUNT, nodeLayer));
			}
			EscapeRoute targetRoute = goal.target.escape;
			if (targetRoute.used) {
				int lastLayer = (states[states.Count - 1] / DIR_COUNT) % LAYER_COUNT;
				if (targetRoute.hasBend) {
					path.Add(new PathVertex(targetRoute.bend, lastLayer, -1));
				}
				path.Add(new PathVertex(targetRoute.terminal, lastLayer, -1));
			}
			return path;
		}

		/// <summary>
		/// 見つけた経路をネットの配線として登録する
		/// </summary>
		/// <param name="net">配線するネット</param>
		/// <param name="path">経路</param>
		/// <param name="treeNodes">このネットの配線が通る格子点</param>
		/// <param name="connection">配線する接続の番号。接続ごとに配線しないときは-1</param>
		private void CommitPath(AutoRouteNet net, List<PathVertex> path, HashSet<int> treeNodes, int connection)
		{
			foreach (PathVertex v in path) {
				if (v.nodeLayer >= 0) {
					treeNodes.Add(v.nodeLayer);
				}
			}
			List<AutoRouteSegment> segments = new List<AutoRouteSegment>();
			for (int i = 0; i + 1 < path.Count; i++) {
				PathVertex va = path[i];
				PathVertex vb = path[i + 1];
				if (va.pt == vb.pt) {
					if (va.layer != vb.layer && !net.vias.Contains(va.pt)) {
						net.vias.Add(va.pt);
						AutoRouteShape viaShape = AutoRouteShape.CreateSegment(va.pt, va.pt, viaPad, (1 << LAYER_COUNT) - 1, net.id, AutoRouteShapeSource.Routed);
						viaShape.connection = connection;
						net.routedShapes.Add(viaShape);
						obstacles.Add(viaShape);
					}
					continue;
				}
				if (segments.Count > 0) {
					AutoRouteSegment last = segments[segments.Count - 1];
					if (last.layer == va.layer && last.p1 == va.pt && IsSameDirection(last.p0, last.p1, vb.pt)) {
						last.p1 = vb.pt;
						continue;
					}
				}
				segments.Add(new AutoRouteSegment(va.pt, vb.pt, va.layer));
			}
			foreach (AutoRouteSegment seg in segments) {
				net.segments.Add(seg);
				AutoRouteShape shape = AutoRouteShape.CreateSegment(seg.p0, seg.p1, net.width, 1 << seg.layer, net.id, AutoRouteShapeSource.Routed);
				shape.connection = connection;
				net.routedShapes.Add(shape);
				obstacles.Add(shape);
			}
		}

		/// <summary>
		/// 線分を延ばした方向に点があるかどうかを返す
		/// </summary>
		/// <param name="a">線分の始点</param>
		/// <param name="b">線分の終点</param>
		/// <param name="c">調べる点</param>
		/// <returns>cがaからbへ向かう方向の延長上にあるときtrueを返す</returns>
		private static bool IsSameDirection(Point a, Point b, Point c)
		{
			if (AutoRouteGeom.Orientation(a, b, c) != 0) return false;
			long dot = ((long)b.X - a.X) * ((long)c.X - b.X) + ((long)b.Y - a.Y) * ((long)c.Y - b.Y);
			return dot > 0;
		}

		/// <summary>
		/// 線分の途中にある接続点で線分を分割した配線を返す
		/// </summary>
		/// <param name="segments">分割する配線</param>
		/// <param name="vias">配線のビアの位置</param>
		/// <param name="islands">配線が結ぶ島ごとの接続点</param>
		/// <returns>分割した線分の並びを返す</returns>
		/// <remarks>
		/// MBEでは端点の座標が一致するときだけ接続とみなすため、
		/// 配線の分岐点や接続点が線分の途中にあるときは、その点で線分を分割する
		/// </remarks>
		private static List<AutoRouteSegment> SplitAtJunctions(List<AutoRouteSegment> segments, List<Point> vias,
															   List<List<AutoRouteTerminal>> islands)
		{
			List<Point>[] junctions = new List<Point>[LAYER_COUNT];
			for (int layer = 0; layer < LAYER_COUNT; layer++) {
				junctions[layer] = new List<Point>();
			}
			foreach (AutoRouteSegment seg in segments) {
				junctions[seg.layer].Add(seg.p0);
				junctions[seg.layer].Add(seg.p1);
			}
			foreach (Point via in vias) {
				for (int layer = 0; layer < LAYER_COUNT; layer++) {
					junctions[layer].Add(via);
				}
			}
			foreach (List<AutoRouteTerminal> island in islands) {
				foreach (AutoRouteTerminal term in island) {
					for (int layer = 0; layer < LAYER_COUNT; layer++) {
						if ((term.layerMask & (1 << layer)) != 0) {
							junctions[layer].Add(term.pt);
						}
					}
				}
			}

			List<AutoRouteSegment> result = new List<AutoRouteSegment>();
			foreach (AutoRouteSegment seg in segments) {
				List<Point> inner = new List<Point>();
				foreach (Point pt in junctions[seg.layer]) {
					if (AutoRouteGeom.IsInsideSegment(pt, seg.p0, seg.p1) && !inner.Contains(pt)) {
						inner.Add(pt);
					}
				}
				Point start = seg.p0;
				inner.Sort(delegate(Point pa, Point pb) {
					return AutoRouteGeom.Dist(start, pa).CompareTo(AutoRouteGeom.Dist(start, pb));
				});
				Point prev = seg.p0;
				foreach (Point pt in inner) {
					result.Add(new AutoRouteSegment(prev, pt, seg.layer));
					prev = pt;
				}
				result.Add(new AutoRouteSegment(prev, seg.p1, seg.layer));
			}
			return result;
		}

		/// <summary>
		/// 格子点の座標を返す
		/// </summary>
		/// <param name="node">格子点の番号</param>
		/// <returns>格子点の図面座標を返す</returns>
		private Point NodePoint(int node)
		{
			long ix = node % nx + ixMin;
			long iy = node / nx + iyMin;
			return new Point((int)(originX + ix * pitchX), (int)(originY + iy * pitchY));
		}

		/// <summary>
		/// 負の数にも対応した切り捨ての除算の結果を返す
		/// </summary>
		/// <param name="a">被除数</param>
		/// <param name="b">除数(正の数)</param>
		/// <returns>a/bを超えない最大の整数を返す</returns>
		private static long FloorDiv(long a, long b)
		{
			long q = a / b;
			if ((a % b) != 0 && a < 0) q--;
			return q;
		}

		private int clearance;
		private bool allow45;
		private int layerMask;
		private int viaPad;
		private bool useVia;
		private int pitchX;
		private int pitchY;
		private long ixMin;
		private long iyMin;
		private int nx;
		private int ny;
		private int originX;
		private int originY;
		private AutoRouteStatus status;
		private List<AutoRouteNet> nets;
		private AutoRouteObstacleMap obstacles;

		private double[] stepLen;
		private double bendCost;
		private double viaCost;
		private double[] gScore;
		private int[] parent;
		private int[] gStamp;
		private int[] closedStamp;
		private int[] edgeStamp;
		private byte[] edgeValue;
		private int[] viaStamp;
		private byte[] viaValue;
		private int searchStamp;
		private AutoRouteHeap heap;
		private List<GoalCandidate> goalList;
		private Dictionary<int, List<TargetInfo>> targetMap;
		private List<Point> targetPoints;
		private Dictionary<int, EscapeRoute> sourceEscape;
		private AutoRouteNet currentNet;
		private int currentSourceMask;
		private AutoRouteConnectionScope currentScope;
	}

	/// <summary>
	/// 自動配線の探索で使う優先度付きキュー(二分ヒープ)
	/// </summary>
	class AutoRouteHeap
	{
		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AutoRouteHeap()
		{
			items = new List<Item>();
		}

		/// <summary>
		/// 要素数の取得
		/// </summary>
		public int Count
		{
			get { return items.Count; }
		}

		/// <summary>
		/// 全要素の削除
		/// </summary>
		public void Clear()
		{
			items.Clear();
		}

		/// <summary>
		/// 要素の追加
		/// </summary>
		/// <param name="value">追加する値</param>
		/// <param name="key">優先度(小さいほど先に取り出す)</param>
		/// <param name="tieBreak">優先度が同じときの順位(小さいほど先に取り出す)</param>
		public void Push(int value, double key, double tieBreak)
		{
			Item item;
			item.value = value;
			item.key = key;
			item.tieBreak = tieBreak;
			items.Add(item);
			int i = items.Count - 1;
			while (i > 0) {
				int p = (i - 1) / 2;
				if (!Less(items[i], items[p])) break;
				Item tmp = items[i];
				items[i] = items[p];
				items[p] = tmp;
				i = p;
			}
		}

		/// <summary>
		/// 優先度が最も高い要素を取り出して返す
		/// </summary>
		/// <returns>取り出した値を返す</returns>
		public int Pop()
		{
			Item top = items[0];
			int last = items.Count - 1;
			items[0] = items[last];
			items.RemoveAt(last);
			int i = 0;
			int count = items.Count;
			while (true) {
				int l = i * 2 + 1;
				int r = l + 1;
				int m = i;
				if (l < count && Less(items[l], items[m])) m = l;
				if (r < count && Less(items[r], items[m])) m = r;
				if (m == i) break;
				Item tmp = items[i];
				items[i] = items[m];
				items[m] = tmp;
				i = m;
			}
			return top.value;
		}

		/// <summary>
		/// 要素の優先度を比較した結果を返す
		/// </summary>
		/// <param name="a">比較する要素</param>
		/// <param name="b">比較する要素</param>
		/// <returns>aを先に取り出すときtrueを返す</returns>
		private static bool Less(Item a, Item b)
		{
			if (a.key != b.key) return a.key < b.key;
			return a.tieBreak < b.tieBreak;
		}

		private struct Item
		{
			public int value;
			public double key;
			public double tieBreak;
		}

		private List<Item> items;
	}
}
