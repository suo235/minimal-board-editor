using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace mbe
{
	/// <summary>
	/// 図面に対する自動配線の実行
	/// </summary>
	/// <remarks>
	/// 図面要素から配線対象のネットと障害物を作り、AutoRouterの配線結果を図面要素に変換する。
	/// 位置ロックしていない、部品に属さないCMP/SOLの線を仮配線とみなして引き直す。
	/// 仮配線が結んでいた接続点を保つ設定のときは、その接続点どうしを接続ごとに結ぶ。
	/// </remarks>
	class AutoRouteJob
	{
		/// <summary>
		/// 基板外形がないときに、図面要素の外接矩形の周囲に加える余白
		/// </summary>
		public const int AREA_MARGIN = 50000;

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="param">自動配線の設定値</param>
		/// <param name="gridOrigin">グリッドの原点</param>
		/// <param name="pitchX">グリッドの水平方向の間隔</param>
		/// <param name="pitchY">グリッドの垂直方向の間隔</param>
		public AutoRouteJob(AutoRouteParam param, Point gridOrigin, int pitchX, int pitchY)
		{
			this.param = param;
			this.gridOrigin = gridOrigin;
			this.pitchX = pitchX;
			this.pitchY = pitchY;
			removeList = new List<MbeObj>();
			addList = new List<MbeObj>();
			status = AutoRouteStatus.NoError;
			routedNetCount = 0;
			failedNetCount = 0;
			viaCount = 0;
		}

		/// <summary>
		/// 削除する図面要素(引き直した仮配線)の取得
		/// </summary>
		public List<MbeObj> RemoveList
		{
			get { return removeList; }
		}

		/// <summary>
		/// 追加する図面要素(自動配線の結果)の取得
		/// </summary>
		public List<MbeObj> AddList
		{
			get { return addList; }
		}

		/// <summary>
		/// 実行結果の取得
		/// </summary>
		public AutoRouteStatus Status
		{
			get { return status; }
		}

		/// <summary>
		/// 配線できたネットの数の取得
		/// </summary>
		public int RoutedNetCount
		{
			get { return routedNetCount; }
		}

		/// <summary>
		/// 配線できなかったネットの数の取得
		/// </summary>
		public int FailedNetCount
		{
			get { return failedNetCount; }
		}

		/// <summary>
		/// 追加したビアの数の取得
		/// </summary>
		public int ViaCount
		{
			get { return viaCount; }
		}

		/// <summary>
		/// 自動配線の実行
		/// </summary>
		/// <param name="mainList">図面要素のメインリスト</param>
		/// <remarks>
		/// 図面要素は変更しない。変更内容はRemoveListとAddListに入る
		/// </remarks>
		public void Execute(LinkedList<MbeObj> mainList)
		{
			//ネット番号の取得
			Dictionary<MbeObj, int> netOf = new Dictionary<MbeObj, int>();
			List<MbeObj> copperList = new List<MbeObj>();
			MbeNetOut netOut = new MbeNetOut();
			netOut.SetMbeObjData(mainList);
			LinkedList<MbeObj> netObjList = new LinkedList<MbeObj>();
			int netNum = 0;
			while (netOut.GetNet(netObjList, false)) {
				netNum++;
				foreach (MbeObj obj in netObjList) {
					netOf[obj] = netNum;
				}
			}
			copperList.AddRange(netOut.workList);
			netOut.CleanUp();

			//仮配線の抽出
			HashSet<MbeObj> reroutableSet = new HashSet<MbeObj>();
			Dictionary<int, List<MbeObjLine>> reroutableByNet = new Dictionary<int, List<MbeObjLine>>();
			foreach (MbeObj obj in mainList) {
				if (!IsReroutable(obj)) continue;
				int net;
				if (!netOf.TryGetValue(obj, out net)) continue;
				reroutableSet.Add(obj);
				List<MbeObjLine> lines;
				if (!reroutableByNet.TryGetValue(net, out lines)) {
					lines = new List<MbeObjLine>();
					reroutableByNet[net] = lines;
				}
				lines.Add((MbeObjLine)obj);
			}

			//固定の銅箔をネットごとに分ける
			Dictionary<int, LinkedList<MbeObj>> fixedByNet = new Dictionary<int, LinkedList<MbeObj>>();
			foreach (MbeObj obj in copperList) {
				if (reroutableSet.Contains(obj)) continue;
				int net;
				if (!netOf.TryGetValue(obj, out net)) continue;
				if (!reroutableByNet.ContainsKey(net)) continue;
				LinkedList<MbeObj> list;
				if (!fixedByNet.TryGetValue(net, out list)) {
					list = new LinkedList<MbeObj>();
					fixedByNet[net] = list;
				}
				list.AddLast(obj);
			}

			//配線対象のネットの作成
			Dictionary<MbeObj, int> islandOf = new Dictionary<MbeObj, int>();
			List<AutoRouteNet> routeNets = new List<AutoRouteNet>();
			foreach (KeyValuePair<int, List<MbeObjLine>> pair in reroutableByNet) {
				LinkedList<MbeObj> fixedList;
				if (!fixedByNet.TryGetValue(pair.Key, out fixedList)) continue;
				List<List<AutoRouteTerminal>> islands = GetIslands(fixedList, islandOf);
				if (islands.Count < 2) continue;
				int width = 0;
				foreach (MbeObjLine line in pair.Value) {
					width = Math.Max(width, line.LineWidth);
				}
				AutoRouteNet routeNet = new AutoRouteNet(pair.Key, width);
				routeNet.islands = islands;
				if (param.KeepConnections) {
					routeNet.connections = BuildConnections(pair.Value, islands);
					if (routeNet.connections.Count == 0) continue;
				}
				LinkedList<MbeGapChkObj> chkList = new LinkedList<MbeGapChkObj>();
				foreach (MbeObjLine line in pair.Value) {
					line.GenerateGapChkData(chkList, pair.Key);
				}
				routeNet.originalShapes = ConvertShapes(chkList, pair.Key);
				routeNets.Add(routeNet);
			}
			if (routeNets.Count == 0) return;
			Dictionary<int, AutoRouteNet> routeNetById = new Dictionary<int, AutoRouteNet>();
			foreach (AutoRouteNet routeNet in routeNets) {
				routeNetById[routeNet.id] = routeNet;
			}

			//障害物の作成
			List<AutoRouteShape> staticShapes = new List<AutoRouteShape>();
			foreach (MbeObj obj in copperList) {
				int net;
				if (!netOf.TryGetValue(obj, out net)) net = -1;
				//配線対象のネットの仮配線は障害物にしない
				if (reroutableSet.Contains(obj) && routeNetById.ContainsKey(net)) continue;
				LinkedList<MbeGapChkObj> chkList = new LinkedList<MbeGapChkObj>();
				obj.GenerateGapChkData(chkList, net);
				List<AutoRouteShape> shapes = ConvertShapes(chkList, net);
				int island;
				if (islandOf.TryGetValue(obj, out island)) {
					foreach (AutoRouteShape shape in shapes) {
						shape.island = island;
					}
				}
				staticShapes.AddRange(shapes);
			}
			bool noOutline = true;
			MbeRect outlineRect = new MbeRect();
			foreach (MbeObj obj in mainList) {
				if (obj.DeleteCount >= 0) continue;
				if (obj.Id() == MbeObjID.MbeComponent) {
					foreach (MbeObj content in ((MbeObjComponent)obj).ContentsObj) {
						AddNonCopperShapes(content, false, staticShapes, ref noOutline, ref outlineRect);
					}
				} else {
					AddNonCopperShapes(obj, true, staticShapes, ref noOutline, ref outlineRect);
				}
			}

			//配線する範囲
			MbeRect area;
			if (!noOutline) {
				area = outlineRect;
			} else {
				bool first = true;
				area = new MbeRect();
				foreach (AutoRouteShape shape in staticShapes) {
					AddToRect(ref area, ref first, shape.left, shape.bottom, shape.right, shape.top);
				}
				foreach (AutoRouteNet routeNet in routeNets) {
					foreach (AutoRouteShape shape in routeNet.originalShapes) {
						AddToRect(ref area, ref first, shape.left, shape.bottom, shape.right, shape.top);
					}
				}
				area = new MbeRect(new Point(area.L - AREA_MARGIN, area.T + AREA_MARGIN),
								   new Point(area.R + AREA_MARGIN, area.B - AREA_MARGIN));
			}

			AutoRouter router = new AutoRouter(area, gridOrigin, pitchX, pitchY, param.Clearance, param.Allow45, param.LayerMask,
											   (param.UseVia ? param.ViaPad : 0));
			status = router.Status;
			if (status != AutoRouteStatus.NoError) return;
			foreach (AutoRouteShape shape in staticShapes) {
				router.AddStaticShape(shape);
			}
			foreach (AutoRouteNet routeNet in routeNets) {
				router.AddNet(routeNet);
			}
			router.Route();

			//結果の変換
			foreach (AutoRouteNet routeNet in routeNets) {
				if (!routeNet.routed) {
					failedNetCount++;
					continue;
				}
				routedNetCount++;
				foreach (MbeObjLine line in reroutableByNet[routeNet.id]) {
					removeList.Add(line);
				}
				foreach (AutoRouteSegment seg in routeNet.segments) {
					MbeObjLine line = new MbeObjLine();
					line.Layer = (seg.layer == 0 ? MbeLayer.LayerValue.CMP : MbeLayer.LayerValue.SOL);
					line.LineWidth = routeNet.width;
					line.LineStyle = MbeObjLine.MbeLineStyle.Straight;
					line.SetPos(seg.p0, 0);
					line.SetPos(seg.p1, 1);
					addList.Add(line);
				}
				foreach (Point pt in routeNet.vias) {
					MbeObjPTH via = new MbeObjPTH();
					via.Diameter = param.ViaDrill;
					via.PadSize = new Size(param.ViaPad, param.ViaPad);
					via.No_ResistMask = param.NoResistMask;
					via.Shape = MbeObjPin.PadShape.Obround;
					via.SetPos(pt, 0);
					addList.Add(via);
					viaCount++;
				}
			}
		}

		/// <summary>
		/// 引き直しの対象の線かどうかを返す
		/// </summary>
		/// <param name="obj">メインリストの図面要素</param>
		/// <returns>削除されておらず、位置ロックしていないCMP/SOLの線のときtrueを返す</returns>
		private static bool IsReroutable(MbeObj obj)
		{
			if (obj.DeleteCount >= 0) return false;
			if (obj.Id() != MbeObjID.MbeLine) return false;
			if (obj.PositionLocked) return false;
			return obj.Layer == MbeLayer.LayerValue.CMP || obj.Layer == MbeLayer.LayerValue.SOL;
		}

		/// <summary>
		/// 固定の銅箔のつながっているかたまり(島)ごとの接続点を返す
		/// </summary>
		/// <param name="fixedList">1つのネットに属する固定の銅箔</param>
		/// <param name="islandOf">図面要素ごとの島の番号を追加する辞書</param>
		/// <returns>島ごとの接続点のリストを返す</returns>
		private static List<List<AutoRouteTerminal>> GetIslands(LinkedList<MbeObj> fixedList, Dictionary<MbeObj, int> islandOf)
		{
			List<List<AutoRouteTerminal>> islands = new List<List<AutoRouteTerminal>>();
			HashSet<MbeObj> assigned = new HashSet<MbeObj>();
			MbeConChk conChk = new MbeConChk();
			foreach (MbeObj startObj in fixedList) {
				if (assigned.Contains(startObj)) continue;
				conChk.Clear();
				conChk.ScanData(startObj, fixedList);
				List<AutoRouteTerminal> terminals = new List<AutoRouteTerminal>();
				List<MbeObj> members = new List<MbeObj>();
				foreach (MbeObj obj in fixedList) {
					if (!obj.ConnectionCheckActive) continue;
					assigned.Add(obj);
					members.Add(obj);
					AddTerminals(obj, terminals);
				}
				assigned.Add(startObj);
				if (!members.Contains(startObj)) {
					members.Add(startObj);
				}
				AddTerminals(startObj, terminals);
				foreach (MbeObj obj in fixedList) {
					obj.ClearConnectCheck();
				}
				if (terminals.Count > 0) {
					foreach (MbeObj obj in members) {
						islandOf[obj] = islands.Count;
					}
					islands.Add(terminals);
				}
			}
			return islands;
		}

		/// <summary>
		/// 仮配線が結んでいた接続点を接続ごとにまとめた結果を返す
		/// </summary>
		/// <param name="lines">1つのネットの仮配線</param>
		/// <param name="islands">ネットの島ごとの接続点</param>
		/// <returns>2つ以上の島を結ぶ接続のリストを返す</returns>
		/// <remarks>
		/// 接続点以外の点で端点が一致する仮配線を1つの接続にまとめる。
		/// 接続点で端点が一致する仮配線は、その接続点で別の接続に分ける
		/// </remarks>
		private static List<AutoRouteConnection> BuildConnections(List<MbeObjLine> lines, List<List<AutoRouteTerminal>> islands)
		{
			int count = lines.Count;
			int[] root = new int[count];
			for (int i = 0; i < count; i++) {
				root[i] = i;
			}
			Dictionary<Point, int>[] freeEnds = { new Dictionary<Point, int>(), new Dictionary<Point, int>() };
			for (int i = 0; i < count; i++) {
				int layerBit = LayerBit(lines[i].Layer);
				Dictionary<Point, int> ends = freeEnds[layerBit == AutoRouteParam.LAYER_BIT_CMP ? 0 : 1];
				for (int e = 0; e < 2; e++) {
					Point pt = lines[i].GetPos(e);
					int island;
					AutoRouteTerminal term;
					if (FindTerminal(islands, pt, layerBit, out island, out term)) continue;
					int other;
					if (ends.TryGetValue(pt, out other)) {
						root[FindRoot(root, i)] = FindRoot(root, other);
					} else {
						ends[pt] = i;
					}
				}
			}

			Dictionary<int, AutoRouteConnection> connByRoot = new Dictionary<int, AutoRouteConnection>();
			List<AutoRouteConnection> order = new List<AutoRouteConnection>();
			for (int i = 0; i < count; i++) {
				int r = FindRoot(root, i);
				AutoRouteConnection conn;
				if (!connByRoot.TryGetValue(r, out conn)) {
					conn = new AutoRouteConnection();
					connByRoot[r] = conn;
					order.Add(conn);
				}
				int layerBit = LayerBit(lines[i].Layer);
				for (int e = 0; e < 2; e++) {
					int island;
					AutoRouteTerminal term;
					if (!FindTerminal(islands, lines[i].GetPos(e), layerBit, out island, out term)) continue;
					int index = conn.islandIndex.IndexOf(island);
					if (index < 0) {
						conn.islandIndex.Add(island);
						conn.islands.Add(new List<AutoRouteTerminal>());
						index = conn.islands.Count - 1;
					}
					if (!conn.islands[index].Contains(term)) {
						conn.islands[index].Add(term);
					}
				}
			}

			//1つの島だけに触れる仮配線は島どうしを結ばないので除き、同じ接続点を結ぶ接続は1つにまとめる
			List<AutoRouteConnection> result = new List<AutoRouteConnection>();
			HashSet<string> keys = new HashSet<string>();
			foreach (AutoRouteConnection conn in order) {
				if (conn.islands.Count < 2) continue;
				if (!keys.Add(ConnectionKey(conn))) continue;
				result.Add(conn);
			}
			result.Sort(CompareConnectionSize);
			return result;
		}

		/// <summary>
		/// 座標と配線層が一致する接続点を探す
		/// </summary>
		/// <param name="islands">ネットの島ごとの接続点</param>
		/// <param name="pt">座標</param>
		/// <param name="layerBit">配線層のビット</param>
		/// <param name="island">見つけた接続点の島の番号</param>
		/// <param name="term">見つけた接続点</param>
		/// <returns>見つかったときtrueを返す</returns>
		private static bool FindTerminal(List<List<AutoRouteTerminal>> islands, Point pt, int layerBit, out int island, out AutoRouteTerminal term)
		{
			for (int i = 0; i < islands.Count; i++) {
				foreach (AutoRouteTerminal t in islands[i]) {
					if (t.pt == pt && (t.layerMask & layerBit) != 0) {
						island = i;
						term = t;
						return true;
					}
				}
			}
			island = -1;
			term = null;
			return false;
		}

		/// <summary>
		/// 仮配線の番号が属するまとまりの代表の番号を返す
		/// </summary>
		/// <param name="root">仮配線ごとの親の番号</param>
		/// <param name="i">仮配線の番号</param>
		/// <returns>まとまりの代表の番号を返す</returns>
		private static int FindRoot(int[] root, int i)
		{
			while (root[i] != i) {
				root[i] = root[root[i]];
				i = root[i];
			}
			return i;
		}

		/// <summary>
		/// 接続が結ぶ接続点を表す文字列を返す
		/// </summary>
		/// <param name="conn">接続</param>
		/// <returns>接続点の座標を並べ替えて連結した文字列を返す</returns>
		private static string ConnectionKey(AutoRouteConnection conn)
		{
			List<string> points = new List<string>();
			foreach (List<AutoRouteTerminal> island in conn.islands) {
				foreach (AutoRouteTerminal term in island) {
					points.Add(String.Format("{0},{1}", term.pt.X, term.pt.Y));
				}
			}
			points.Sort(String.CompareOrdinal);
			return String.Join(";", points.ToArray());
		}

		/// <summary>
		/// 接続の大きさを比較した結果を返す
		/// </summary>
		/// <param name="conn1">比較する接続</param>
		/// <param name="conn2">比較する接続</param>
		/// <returns>接続点の外接矩形の半周長が小さいほうを前にする比較結果を返す</returns>
		private static int CompareConnectionSize(AutoRouteConnection conn1, AutoRouteConnection conn2)
		{
			return HalfPerimeter(conn1).CompareTo(HalfPerimeter(conn2));
		}

		/// <summary>
		/// 接続の接続点の外接矩形の半周長を返す
		/// </summary>
		/// <param name="conn">接続</param>
		/// <returns>外接矩形の幅と高さの和を返す</returns>
		private static long HalfPerimeter(AutoRouteConnection conn)
		{
			long l = long.MaxValue;
			long r = long.MinValue;
			long b = long.MaxValue;
			long t = long.MinValue;
			foreach (List<AutoRouteTerminal> island in conn.islands) {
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
		/// 図面要素の接続点の追加
		/// </summary>
		/// <param name="obj">固定の銅箔の図面要素</param>
		/// <param name="terminals">接続点を追加するリスト</param>
		private static void AddTerminals(MbeObj obj, List<AutoRouteTerminal> terminals)
		{
			int layerBit = LayerBit(obj.Layer);
			switch (obj.Id()) {
				case MbeObjID.MbePTH:
					AddTerminal(terminals, obj.GetPos(0), AutoRouteParam.LAYER_BIT_CMP | AutoRouteParam.LAYER_BIT_SOL, TerminalReach(obj, obj.GetPos(0)));
					break;
				case MbeObjID.MbePinSMD:
					AddTerminal(terminals, obj.GetPos(0), layerBit, TerminalReach(obj, obj.GetPos(0)));
					break;
				case MbeObjID.MbeLine:
					AddTerminal(terminals, obj.GetPos(0), layerBit, TerminalReach(obj, obj.GetPos(0)));
					AddTerminal(terminals, obj.GetPos(1), layerBit, TerminalReach(obj, obj.GetPos(1)));
					break;
				case MbeObjID.MbeArc:
					AddTerminal(terminals, obj.GetPos(1), layerBit, TerminalReach(obj, obj.GetPos(1)));
					AddTerminal(terminals, obj.GetPos(2), layerBit, TerminalReach(obj, obj.GetPos(2)));
					break;
			}
		}

		/// <summary>
		/// 接続点から、接続点を持つ銅箔の縁までの最大の距離を返す
		/// </summary>
		/// <param name="obj">固定の銅箔の図面要素</param>
		/// <param name="pt">接続点の座標</param>
		/// <returns>パッドは接続点から最も遠い縁までの距離、線と円弧は線幅の半分を返す</returns>
		private static int TerminalReach(MbeObj obj, Point pt)
		{
			LinkedList<MbeGapChkObj> chkList = new LinkedList<MbeGapChkObj>();
			obj.GenerateGapChkData(chkList, -1);
			bool isWire = (obj.Id() == MbeObjID.MbeLine || obj.Id() == MbeObjID.MbeArc);
			double reach = 0;
			foreach (AutoRouteShape shape in ConvertShapes(chkList, -1)) {
				double d;
				if (shape.kind == AutoRouteShapeKind.Segment) {
					d = shape.width / 2.0;
					if (!isWire) {
						d += Math.Max(AutoRouteGeom.Dist(pt, shape.p0), AutoRouteGeom.Dist(pt, shape.p1));
					}
				} else {
					d = Math.Max(Math.Max(AutoRouteGeom.Dist(pt, new Point(shape.rc.L, shape.rc.B)), AutoRouteGeom.Dist(pt, new Point(shape.rc.R, shape.rc.B))),
								 Math.Max(AutoRouteGeom.Dist(pt, new Point(shape.rc.L, shape.rc.T)), AutoRouteGeom.Dist(pt, new Point(shape.rc.R, shape.rc.T))));
				}
				reach = Math.Max(reach, d);
			}
			return (int)Math.Ceiling(reach);
		}

		/// <summary>
		/// 接続点の追加
		/// </summary>
		/// <param name="terminals">接続点を追加するリスト</param>
		/// <param name="pt">接続点の座標</param>
		/// <param name="layerMask">接続できる配線層のビット</param>
		/// <param name="reach">接続点から、接続点を持つ銅箔の縁までの最大の距離</param>
		/// <remarks>
		/// 同じ座標の接続点があるときは、接続できる配線層と銅箔の縁までの距離をまとめる
		/// </remarks>
		private static void AddTerminal(List<AutoRouteTerminal> terminals, Point pt, int layerMask, int reach)
		{
			if (layerMask == 0) return;
			foreach (AutoRouteTerminal term in terminals) {
				if (term.pt == pt) {
					term.layerMask |= layerMask;
					term.reach = Math.Max(term.reach, reach);
					return;
				}
			}
			terminals.Add(new AutoRouteTerminal(pt, layerMask, reach));
		}

		/// <summary>
		/// レイヤーに対応する配線層のビットを返す
		/// </summary>
		/// <param name="layer">レイヤー</param>
		/// <returns>CMPとSOLのときは対応するビット、それ以外は0を返す</returns>
		private static int LayerBit(MbeLayer.LayerValue layer)
		{
			if (layer == MbeLayer.LayerValue.CMP) return AutoRouteParam.LAYER_BIT_CMP;
			if (layer == MbeLayer.LayerValue.SOL) return AutoRouteParam.LAYER_BIT_SOL;
			return 0;
		}

		/// <summary>
		/// DRC用の図形を自動配線の障害物に変換した結果を返す
		/// </summary>
		/// <param name="chkList">DRC用の図形</param>
		/// <param name="net">ネット番号。ネットに属さないときは-1</param>
		/// <returns>CMPとSOLの図形を変換したリストを返す</returns>
		private static List<AutoRouteShape> ConvertShapes(LinkedList<MbeGapChkObj> chkList, int net)
		{
			List<AutoRouteShape> shapes = new List<AutoRouteShape>();
			foreach (MbeGapChkObj chkObj in chkList) {
				int layerBit = LayerBit(chkObj.layer);
				if (layerBit == 0) continue;
				AutoRouteShape shape = ConvertShape(chkObj, layerBit, net);
				if (shape != null) {
					shapes.Add(shape);
				}
			}
			return shapes;
		}

		/// <summary>
		/// DRC用の図形1つを自動配線の障害物に変換した結果を返す
		/// </summary>
		/// <param name="chkObj">DRC用の図形</param>
		/// <param name="layerMask">配線層のビット</param>
		/// <param name="net">ネット番号。ネットに属さないときは-1</param>
		/// <returns>変換した図形を返す。変換できないときはnullを返す</returns>
		private static AutoRouteShape ConvertShape(MbeGapChkObj chkObj, int layerMask, int net)
		{
			switch (chkObj.Shape()) {
				case MbeGapChkShape.LINE: {
						MbeGapChkObjLine line = (MbeGapChkObjLine)chkObj;
						return AutoRouteShape.CreateSegment(line.p0, line.p1, line.lineWidth, layerMask, net, AutoRouteShapeSource.Static);
					}
				case MbeGapChkShape.POINT: {
						MbeGapChkObjPoint point = (MbeGapChkObjPoint)chkObj;
						return AutoRouteShape.CreateSegment(point.pt, point.pt, point.dia, layerMask, net, AutoRouteShapeSource.Static);
					}
				case MbeGapChkShape.RECTANGLE: {
						MbeGapChkObjRect rect = (MbeGapChkObjRect)chkObj;
						return AutoRouteShape.CreateRect(rect.rc, layerMask, net, AutoRouteShapeSource.Static);
					}
			}
			return null;
		}

		/// <summary>
		/// 銅箔層の文字、穴、基板外形を障害物として追加する
		/// </summary>
		/// <param name="obj">図面要素</param>
		/// <param name="topLevel">部品に属さない図面要素のときtrue。基板外形はこのときだけ扱う</param>
		/// <param name="shapes">障害物を追加するリスト</param>
		/// <param name="noOutline">基板外形がまだ見つかっていないときtrue。見つかったらfalseにする</param>
		/// <param name="outlineRect">基板外形の外接矩形</param>
		private static void AddNonCopperShapes(MbeObj obj, bool topLevel, List<AutoRouteShape> shapes, ref bool noOutline, ref MbeRect outlineRect)
		{
			LinkedList<MbeGapChkObj> chkList = new LinkedList<MbeGapChkObj>();
			switch (obj.Id()) {
				case MbeObjID.MbeText:
					obj.GenerateGapChkData(chkList, -1);
					shapes.AddRange(ConvertShapes(chkList, -1));
					break;
				case MbeObjID.MbeHole:
					((MbeObjHole)obj).KeepOutData(chkList, -1);
					shapes.AddRange(ConvertShapes(chkList, -1));
					break;
				case MbeObjID.MbeLine:
				case MbeObjID.MbeArc:
					if (!topLevel || obj.Layer != MbeLayer.LayerValue.DIM) break;
					//基板外形はCMPの銅箔と同じ図形に変換し、両面の障害物にする
					MbeObj outline = obj.Duplicate();
					outline.Layer = MbeLayer.LayerValue.CMP;
					outline.GenerateGapChkData(chkList, -1);
					foreach (MbeGapChkObj chkObj in chkList) {
						AutoRouteShape shape = ConvertShape(chkObj, AutoRouteParam.LAYER_BIT_CMP | AutoRouteParam.LAYER_BIT_SOL, -1);
						if (shape == null) continue;
						shapes.Add(shape);
						AddToRect(ref outlineRect, ref noOutline, shape.left, shape.bottom, shape.right, shape.top);
					}
					break;
			}
		}

		/// <summary>
		/// 矩形を広げて範囲を含める
		/// </summary>
		/// <param name="rc">広げる矩形</param>
		/// <param name="first">まだ範囲を含めていないときtrue。含めた後はfalseにする</param>
		/// <param name="l">範囲の左端</param>
		/// <param name="b">範囲の下端</param>
		/// <param name="r">範囲の右端</param>
		/// <param name="t">範囲の上端</param>
		private static void AddToRect(ref MbeRect rc, ref bool first, int l, int b, int r, int t)
		{
			MbeRect add = new MbeRect(new Point(l, t), new Point(r, b));
			if (first) {
				rc = add;
				first = false;
			} else {
				rc.Or(add);
			}
		}

		private AutoRouteParam param;
		private Point gridOrigin;
		private int pitchX;
		private int pitchY;
		private List<MbeObj> removeList;
		private List<MbeObj> addList;
		private AutoRouteStatus status;
		private int routedNetCount;
		private int failedNetCount;
		private int viaCount;
	}
}
