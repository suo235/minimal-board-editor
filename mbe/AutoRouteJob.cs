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
	/// </remarks>
	public class AutoRouteJob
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
			List<AutoRouteNet> routeNets = new List<AutoRouteNet>();
			foreach (KeyValuePair<int, List<MbeObjLine>> pair in reroutableByNet) {
				LinkedList<MbeObj> fixedList;
				if (!fixedByNet.TryGetValue(pair.Key, out fixedList)) continue;
				List<List<AutoRouteTerminal>> islands = GetIslands(fixedList);
				if (islands.Count < 2) continue;
				int width = 0;
				foreach (MbeObjLine line in pair.Value) {
					width = Math.Max(width, line.LineWidth);
				}
				AutoRouteNet routeNet = new AutoRouteNet(pair.Key, width);
				routeNet.islands = islands;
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
				staticShapes.AddRange(ConvertShapes(chkList, net));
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
		/// <returns>島ごとの接続点のリストを返す</returns>
		private static List<List<AutoRouteTerminal>> GetIslands(LinkedList<MbeObj> fixedList)
		{
			List<List<AutoRouteTerminal>> islands = new List<List<AutoRouteTerminal>>();
			HashSet<MbeObj> assigned = new HashSet<MbeObj>();
			MbeConChk conChk = new MbeConChk();
			foreach (MbeObj startObj in fixedList) {
				if (assigned.Contains(startObj)) continue;
				conChk.Clear();
				conChk.ScanData(startObj, fixedList);
				List<AutoRouteTerminal> terminals = new List<AutoRouteTerminal>();
				foreach (MbeObj obj in fixedList) {
					if (!obj.ConnectionCheckActive) continue;
					assigned.Add(obj);
					AddTerminals(obj, terminals);
				}
				assigned.Add(startObj);
				AddTerminals(startObj, terminals);
				foreach (MbeObj obj in fixedList) {
					obj.ClearConnectCheck();
				}
				if (terminals.Count > 0) {
					islands.Add(terminals);
				}
			}
			return islands;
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
					AddTerminal(terminals, obj.GetPos(0), AutoRouteParam.LAYER_BIT_CMP | AutoRouteParam.LAYER_BIT_SOL);
					break;
				case MbeObjID.MbePinSMD:
					AddTerminal(terminals, obj.GetPos(0), layerBit);
					break;
				case MbeObjID.MbeLine:
					AddTerminal(terminals, obj.GetPos(0), layerBit);
					AddTerminal(terminals, obj.GetPos(1), layerBit);
					break;
				case MbeObjID.MbeArc:
					AddTerminal(terminals, obj.GetPos(1), layerBit);
					AddTerminal(terminals, obj.GetPos(2), layerBit);
					break;
			}
		}

		/// <summary>
		/// 接続点の追加
		/// </summary>
		/// <param name="terminals">接続点を追加するリスト</param>
		/// <param name="pt">接続点の座標</param>
		/// <param name="layerMask">接続できる配線層のビット</param>
		/// <remarks>
		/// 同じ座標の接続点があるときは、接続できる配線層をまとめる
		/// </remarks>
		private static void AddTerminal(List<AutoRouteTerminal> terminals, Point pt, int layerMask)
		{
			if (layerMask == 0) return;
			foreach (AutoRouteTerminal term in terminals) {
				if (term.pt == pt) {
					term.layerMask |= layerMask;
					return;
				}
			}
			terminals.Add(new AutoRouteTerminal(pt, layerMask));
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
