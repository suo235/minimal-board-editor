using System;
using System.Collections.Generic;
using System.Drawing;
using System.Text;

namespace mbe
{
	/// <summary>
	/// 自動配線の障害物の種類
	/// </summary>
	public enum AutoRouteShapeKind
	{
		Segment,
		Rect
	}

	/// <summary>
	/// 自動配線の障害物の由来
	/// </summary>
	public enum AutoRouteShapeSource
	{
		Static = 0x01,		//配線対象外の銅箔、穴、基板外形など
		Routed = 0x02,		//自動配線で引いた配線
		Restored = 0x04		//配線できなかったネットの元の配線
	}

	/// <summary>
	/// 自動配線の障害物の図形
	/// </summary>
	public class AutoRouteShape
	{
		public AutoRouteShapeKind kind;
		public Point p0;
		public Point p1;
		public int width;
		public MbeRect rc;
		public int layerMask;
		public int net;
		public AutoRouteShapeSource source;
		public int island;		//配線対象外の銅箔の島の番号。島に属さないときは-1
		public int connection;	//自動配線で引いた配線の接続の番号。接続ごとに配線しないときは-1
		public bool alive;
		public int queryStamp;
		public int left;
		public int bottom;
		public int right;
		public int top;

		/// <summary>
		/// 幅のある線分の図形を返す
		/// </summary>
		/// <param name="p0">端点</param>
		/// <param name="p1">端点</param>
		/// <param name="width">線幅</param>
		/// <param name="layerMask">配線層のビット</param>
		/// <param name="net">ネット番号。ネットに属さないときは-1</param>
		/// <param name="source">図形の由来</param>
		/// <returns>作成した図形を返す</returns>
		/// <remarks>
		/// p0とp1が同じ点のときは直径widthの円を表す
		/// </remarks>
		public static AutoRouteShape CreateSegment(Point p0, Point p1, int width, int layerMask, int net, AutoRouteShapeSource source)
		{
			AutoRouteShape shape = new AutoRouteShape();
			shape.kind = AutoRouteShapeKind.Segment;
			shape.p0 = p0;
			shape.p1 = p1;
			shape.width = width;
			shape.layerMask = layerMask;
			shape.net = net;
			shape.source = source;
			shape.island = -1;
			shape.connection = -1;
			shape.alive = true;
			int half = (width + 1) / 2;
			shape.left = Math.Min(p0.X, p1.X) - half;
			shape.right = Math.Max(p0.X, p1.X) + half;
			shape.bottom = Math.Min(p0.Y, p1.Y) - half;
			shape.top = Math.Max(p0.Y, p1.Y) + half;
			return shape;
		}

		/// <summary>
		/// 矩形の図形を返す
		/// </summary>
		/// <param name="rc">矩形</param>
		/// <param name="layerMask">配線層のビット</param>
		/// <param name="net">ネット番号。ネットに属さないときは-1</param>
		/// <param name="source">図形の由来</param>
		/// <returns>作成した図形を返す</returns>
		public static AutoRouteShape CreateRect(MbeRect rc, int layerMask, int net, AutoRouteShapeSource source)
		{
			AutoRouteShape shape = new AutoRouteShape();
			shape.kind = AutoRouteShapeKind.Rect;
			shape.rc = rc;
			shape.layerMask = layerMask;
			shape.net = net;
			shape.source = source;
			shape.island = -1;
			shape.connection = -1;
			shape.alive = true;
			shape.left = rc.L;
			shape.right = rc.R;
			shape.bottom = rc.B;
			shape.top = rc.T;
			return shape;
		}

		/// <summary>
		/// 幅のある線分との間隔を返す
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="w">線分の幅</param>
		/// <returns>図形の縁どうしの最短距離を返す。重なるときは負の値を返すことがある</returns>
		public double GapTo(Point a, Point b, int w)
		{
			if (kind == AutoRouteShapeKind.Segment) {
				return AutoRouteGeom.DistSegSeg(a, b, p0, p1) - w / 2.0 - width / 2.0;
			} else {
				return AutoRouteGeom.DistSegRect(a, b, rc) - w / 2.0;
			}
		}
	}

	/// <summary>
	/// 自動配線で使う幾何計算
	/// </summary>
	public static class AutoRouteGeom
	{
		/// <summary>
		/// 点と線分の距離を返す
		/// </summary>
		/// <param name="p">点</param>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <returns>点と線分の最短距離を返す</returns>
		public static double DistPointSeg(Point p, Point a, Point b)
		{
			double dx = (double)b.X - a.X;
			double dy = (double)b.Y - a.Y;
			double px = (double)p.X - a.X;
			double py = (double)p.Y - a.Y;
			double len2 = dx * dx + dy * dy;
			if (len2 == 0) {
				return Math.Sqrt(px * px + py * py);
			}
			double t = (px * dx + py * dy) / len2;
			if (t < 0) {
				t = 0;
			} else if (t > 1) {
				t = 1;
			}
			double ex = px - t * dx;
			double ey = py - t * dy;
			return Math.Sqrt(ex * ex + ey * ey);
		}

		/// <summary>
		/// 3点の向きを返す
		/// </summary>
		/// <param name="a">始点</param>
		/// <param name="b">1つ目の点</param>
		/// <param name="c">2つ目の点</param>
		/// <returns>左回りのとき1、右回りのとき-1、一直線上のとき0を返す</returns>
		public static int Orientation(Point a, Point b, Point c)
		{
			long v = ((long)b.X - a.X) * ((long)c.Y - a.Y) - ((long)b.Y - a.Y) * ((long)c.X - a.X);
			if (v > 0) return 1;
			if (v < 0) return -1;
			return 0;
		}

		/// <summary>
		/// 一直線上にある点が線分の外接矩形の中にあるかどうかを返す
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="p">調べる点</param>
		/// <returns>外接矩形の中にあるときtrueを返す</returns>
		private static bool OnSegmentBox(Point a, Point b, Point p)
		{
			return p.X >= Math.Min(a.X, b.X) && p.X <= Math.Max(a.X, b.X) &&
				   p.Y >= Math.Min(a.Y, b.Y) && p.Y <= Math.Max(a.Y, b.Y);
		}

		/// <summary>
		/// 2つの線分が交差するかどうかを返す
		/// </summary>
		/// <param name="a">線分1の端点</param>
		/// <param name="b">線分1の端点</param>
		/// <param name="c">線分2の端点</param>
		/// <param name="d">線分2の端点</param>
		/// <returns>接する場合を含めて交差するときtrueを返す</returns>
		public static bool SegIntersect(Point a, Point b, Point c, Point d)
		{
			int o1 = Orientation(a, b, c);
			int o2 = Orientation(a, b, d);
			int o3 = Orientation(c, d, a);
			int o4 = Orientation(c, d, b);
			if (o1 != o2 && o3 != o4) return true;
			if (o1 == 0 && OnSegmentBox(a, b, c)) return true;
			if (o2 == 0 && OnSegmentBox(a, b, d)) return true;
			if (o3 == 0 && OnSegmentBox(c, d, a)) return true;
			if (o4 == 0 && OnSegmentBox(c, d, b)) return true;
			return false;
		}

		/// <summary>
		/// 2つの線分の距離を返す
		/// </summary>
		/// <param name="a">線分1の端点</param>
		/// <param name="b">線分1の端点</param>
		/// <param name="c">線分2の端点</param>
		/// <param name="d">線分2の端点</param>
		/// <returns>2つの線分の最短距離を返す</returns>
		public static double DistSegSeg(Point a, Point b, Point c, Point d)
		{
			if (SegIntersect(a, b, c, d)) return 0;
			double dist = DistPointSeg(a, c, d);
			dist = Math.Min(dist, DistPointSeg(b, c, d));
			dist = Math.Min(dist, DistPointSeg(c, a, b));
			dist = Math.Min(dist, DistPointSeg(d, a, b));
			return dist;
		}

		/// <summary>
		/// 線分と矩形の距離を返す
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="rc">矩形</param>
		/// <returns>線分と矩形の最短距離を返す。線分が矩形の内部にかかるときは0を返す</returns>
		public static double DistSegRect(Point a, Point b, MbeRect rc)
		{
			if (rc.Contains(a) || rc.Contains(b)) return 0;
			Point lt = new Point(rc.L, rc.T);
			Point rt = new Point(rc.R, rc.T);
			Point rb = new Point(rc.R, rc.B);
			Point lb = new Point(rc.L, rc.B);
			double dist = DistSegSeg(a, b, lt, rt);
			if (dist == 0) return 0;
			dist = Math.Min(dist, DistSegSeg(a, b, rt, rb));
			dist = Math.Min(dist, DistSegSeg(a, b, rb, lb));
			dist = Math.Min(dist, DistSegSeg(a, b, lb, lt));
			return dist;
		}

		/// <summary>
		/// 2点間の距離を返す
		/// </summary>
		/// <param name="a">点</param>
		/// <param name="b">点</param>
		/// <returns>2点間の距離を返す</returns>
		public static double Dist(Point a, Point b)
		{
			double dx = (double)b.X - a.X;
			double dy = (double)b.Y - a.Y;
			return Math.Sqrt(dx * dx + dy * dy);
		}

		/// <summary>
		/// 点が線分の内部(端点を除く)にあるかどうかを返す
		/// </summary>
		/// <param name="p">調べる点</param>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <returns>線分の端点を除く内部にあるときtrueを返す</returns>
		public static bool IsInsideSegment(Point p, Point a, Point b)
		{
			if (p == a || p == b) return false;
			if (Orientation(a, b, p) != 0) return false;
			return OnSegmentBox(a, b, p);
		}
	}

	/// <summary>
	/// 接続ごとに配線するときの、配線中の接続の情報
	/// </summary>
	/// <remarks>
	/// 同じネットの図形を障害物とするかどうかの判定に使う
	/// </remarks>
	public class AutoRouteConnectionScope
	{
		public bool[] passableIsland;		//通過してよいネットの島(配線中の接続が結ぶ島)
		public int connection;				//配線中の接続の番号
		public List<Point> terminalPoints;	//配線中の接続の接続点

		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="islandCount">ネットの島の数</param>
		/// <param name="connection">配線中の接続の番号</param>
		public AutoRouteConnectionScope(int islandCount, int connection)
		{
			passableIsland = new bool[islandCount];
			this.connection = connection;
			terminalPoints = new List<Point>();
		}
	}

	/// <summary>
	/// 自動配線の障害物の管理
	/// </summary>
	/// <remarks>
	/// 図形を格子状のバケットに登録して、近くにある図形だけを調べる
	/// </remarks>
	public class AutoRouteObstacleMap
	{
		/// <summary>
		/// コンストラクタ
		/// </summary>
		/// <param name="area">図形を登録する範囲</param>
		/// <param name="bucketSize">バケットの一辺の長さ</param>
		public AutoRouteObstacleMap(MbeRect area, int bucketSize)
		{
			if (bucketSize < 1) bucketSize = 1;
			this.bucketSize = bucketSize;
			originX = area.L;
			originY = area.B;
			nx = (int)Math.Min(MAX_BUCKET_COUNT_1D, (long)area.Width / bucketSize + 1);
			ny = (int)Math.Min(MAX_BUCKET_COUNT_1D, (long)area.Height / bucketSize + 1);
			buckets = new List<AutoRouteShape>[nx * ny];
			stamp = 0;
		}

		/// <summary>
		/// 図形の登録
		/// </summary>
		/// <param name="shape">登録する図形</param>
		public void Add(AutoRouteShape shape)
		{
			shape.alive = true;
			int bx0, by0, bx1, by1;
			BucketRange(shape.left, shape.bottom, shape.right, shape.top, out bx0, out by0, out bx1, out by1);
			for (int by = by0; by <= by1; by++) {
				for (int bx = bx0; bx <= bx1; bx++) {
					int index = by * nx + bx;
					if (buckets[index] == null) {
						buckets[index] = new List<AutoRouteShape>();
					}
					buckets[index].Add(shape);
				}
			}
		}

		/// <summary>
		/// 図形の削除
		/// </summary>
		/// <param name="shape">削除する図形</param>
		public void Remove(AutoRouteShape shape)
		{
			if (!shape.alive) return;
			shape.alive = false;
			int bx0, by0, bx1, by1;
			BucketRange(shape.left, shape.bottom, shape.right, shape.top, out bx0, out by0, out bx1, out by1);
			for (int by = by0; by <= by1; by++) {
				for (int bx = bx0; bx <= bx1; bx++) {
					List<AutoRouteShape> list = buckets[by * nx + bx];
					if (list != null) {
						list.Remove(shape);
					}
				}
			}
		}

		/// <summary>
		/// 幅のある線分を置いたときに間隔が確保されるかどうかを返す
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="w">線分の幅</param>
		/// <param name="layerMask">線分を置く配線層のビット</param>
		/// <param name="net">線分のネット番号</param>
		/// <param name="clearance">確保する間隔</param>
		/// <param name="sourceMask">調べる図形の由来(AutoRouteShapeSourceの組み合わせ)</param>
		/// <param name="blockOwnStatic">同じネットの配線対象外の図形も障害物とするときtrue</param>
		/// <param name="scope">接続ごとに配線するときの、配線中の接続の情報。ネット全体を配線するときはnull</param>
		/// <returns>間隔が確保されるときtrueを返す</returns>
		public bool IsClear(Point a, Point b, int w, int layerMask, int net, int clearance, int sourceMask, bool blockOwnStatic,
							AutoRouteConnectionScope scope)
		{
			return Scan(a, b, w, layerMask, net, clearance, sourceMask, blockOwnStatic, scope, null);
		}

		/// <summary>
		/// 幅のある線分と間隔が確保されない図形のネット番号を集める
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="w">線分の幅</param>
		/// <param name="layerMask">線分を置く配線層のビット</param>
		/// <param name="net">線分のネット番号</param>
		/// <param name="clearance">確保する間隔</param>
		/// <param name="sourceMask">調べる図形の由来(AutoRouteShapeSourceの組み合わせ)</param>
		/// <param name="conflictNets">ネット番号を追加する集合</param>
		public void CollectConflicts(Point a, Point b, int w, int layerMask, int net, int clearance, int sourceMask, HashSet<int> conflictNets)
		{
			Scan(a, b, w, layerMask, net, clearance, sourceMask, false, null, conflictNets);
		}

		/// <summary>
		/// 線分の周囲の図形を調べる
		/// </summary>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="w">線分の幅</param>
		/// <param name="layerMask">線分を置く配線層のビット</param>
		/// <param name="net">線分のネット番号</param>
		/// <param name="clearance">確保する間隔</param>
		/// <param name="sourceMask">調べる図形の由来</param>
		/// <param name="blockOwnStatic">同じネットの配線対象外の図形も障害物とするときtrue</param>
		/// <param name="scope">接続ごとに配線するときの、配線中の接続の情報。ネット全体を配線するときはnull</param>
		/// <param name="conflictNets">nullでないときは、間隔が確保されない図形のネット番号をすべて集める</param>
		/// <returns>間隔が確保されない図形がないときtrueを返す</returns>
		private bool Scan(Point a, Point b, int w, int layerMask, int net, int clearance, int sourceMask, bool blockOwnStatic,
						  AutoRouteConnectionScope scope, HashSet<int> conflictNets)
		{
			stamp++;
			int reach = w / 2 + clearance + 2;
			int l = Math.Min(a.X, b.X) - reach;
			int r = Math.Max(a.X, b.X) + reach;
			int bm = Math.Min(a.Y, b.Y) - reach;
			int t = Math.Max(a.Y, b.Y) + reach;
			int bx0, by0, bx1, by1;
			BucketRange(l, bm, r, t, out bx0, out by0, out bx1, out by1);
			bool clear = true;
			for (int by = by0; by <= by1; by++) {
				for (int bx = bx0; bx <= bx1; bx++) {
					List<AutoRouteShape> list = buckets[by * nx + bx];
					if (list == null) continue;
					foreach (AutoRouteShape shape in list) {
						if (shape.queryStamp == stamp) continue;
						shape.queryStamp = stamp;
						if ((shape.layerMask & layerMask) == 0) continue;
						bool ownNet = (net >= 0 && shape.net == net);
						if (ownNet) {
							if (!IsOwnNetObstacle(shape, sourceMask, blockOwnStatic, scope)) continue;
						} else if (((int)shape.source & sourceMask) == 0) {
							continue;
						}
						if (shape.right < l || shape.left > r || shape.top < bm || shape.bottom > t) continue;
						double gap;
						if (ownNet && shape.source == AutoRouteShapeSource.Routed) {
							gap = GapToOtherConnection(shape, a, b, w, clearance, scope.terminalPoints);
						} else {
							gap = shape.GapTo(a, b, w);
						}
						//DRCでの丸めの影響を避けるため、1単位の余裕を持たせる
						if (gap < clearance + 1) {
							if (conflictNets == null) return false;
							clear = false;
							conflictNets.Add(shape.net);
						}
					}
				}
			}
			return clear;
		}

		/// <summary>
		/// 配線するネットと同じネットの図形を障害物とするかどうかを返す
		/// </summary>
		/// <param name="shape">同じネットの図形</param>
		/// <param name="sourceMask">調べる図形の由来</param>
		/// <param name="blockOwnStatic">同じネットの配線対象外の図形も障害物とするときtrue</param>
		/// <param name="scope">接続ごとに配線するときの、配線中の接続の情報。ネット全体を配線するときはnull</param>
		/// <returns>障害物とするときtrueを返す</returns>
		/// <remarks>
		/// 接続ごとに配線するときは、配線中の接続が結ぶ島以外の銅箔と、ほかの接続の配線を障害物とする
		/// </remarks>
		private static bool IsOwnNetObstacle(AutoRouteShape shape, int sourceMask, bool blockOwnStatic, AutoRouteConnectionScope scope)
		{
			switch (shape.source) {
				case AutoRouteShapeSource.Static:
					if ((sourceMask & (int)AutoRouteShapeSource.Static) == 0) return false;
					if (blockOwnStatic) return true;
					if (scope == null || shape.island < 0 || shape.island >= scope.passableIsland.Length) return false;
					return !scope.passableIsland[shape.island];
				case AutoRouteShapeSource.Routed:
					//引き剥がしのために他のネットの配線を無視するときも、同じネットのほかの接続の配線は避ける
					return scope != null && shape.connection != scope.connection;
			}
			return false;
		}

		/// <summary>
		/// 同じネットのほかの接続の配線と、幅のある線分との間隔を返す
		/// </summary>
		/// <param name="shape">ほかの接続の配線の図形</param>
		/// <param name="a">線分の端点</param>
		/// <param name="b">線分の端点</param>
		/// <param name="w">線分の幅</param>
		/// <param name="clearance">確保する間隔</param>
		/// <param name="terminalPoints">配線中の接続の接続点</param>
		/// <returns>図形の縁どうしの最短距離を返す。間隔を調べる必要がないときはdouble.MaxValueを返す</returns>
		/// <remarks>
		/// 配線中の接続と共有する接続点では両方の配線が同じ点で終わるため、
		/// 図形の端点が接続点のときは、接続点の近くで間隔が確保できない部分を除いて調べる
		/// </remarks>
		private static double GapToOtherConnection(AutoRouteShape shape, Point a, Point b, int w, int clearance, List<Point> terminalPoints)
		{
			if (shape.kind != AutoRouteShapeKind.Segment) return shape.GapTo(a, b, w);
			bool trim0 = terminalPoints.Contains(shape.p0);
			bool trim1 = terminalPoints.Contains(shape.p1);
			if (!trim0 && !trim1) return shape.GapTo(a, b, w);

			//判定の余裕と座標の丸めの分を加えた長さだけ除く
			double trim = w / 2.0 + shape.width / 2.0 + clearance + 2;
			double len = AutoRouteGeom.Dist(shape.p0, shape.p1);
			double remain = len - (trim0 ? trim : 0) - (trim1 ? trim : 0);
			if (remain <= 0) return double.MaxValue;
			double ux = (shape.p1.X - shape.p0.X) / len;
			double uy = (shape.p1.Y - shape.p0.Y) / len;
			double t0 = (trim0 ? trim : 0);
			double t1 = len - (trim1 ? trim : 0);
			Point q0 = new Point((int)Math.Round(shape.p0.X + ux * t0), (int)Math.Round(shape.p0.Y + uy * t0));
			Point q1 = new Point((int)Math.Round(shape.p0.X + ux * t1), (int)Math.Round(shape.p0.Y + uy * t1));
			return AutoRouteGeom.DistSegSeg(a, b, q0, q1) - w / 2.0 - shape.width / 2.0;
		}

		/// <summary>
		/// 座標範囲に対応するバケットの範囲を返す
		/// </summary>
		/// <param name="l">範囲の左端</param>
		/// <param name="b">範囲の下端</param>
		/// <param name="r">範囲の右端</param>
		/// <param name="t">範囲の上端</param>
		/// <param name="bx0">左端のバケットの番号</param>
		/// <param name="by0">下端のバケットの番号</param>
		/// <param name="bx1">右端のバケットの番号</param>
		/// <param name="by1">上端のバケットの番号</param>
		private void BucketRange(int l, int b, int r, int t, out int bx0, out int by0, out int bx1, out int by1)
		{
			bx0 = BucketIndex(l, originX, nx);
			bx1 = BucketIndex(r, originX, nx);
			by0 = BucketIndex(b, originY, ny);
			by1 = BucketIndex(t, originY, ny);
		}

		/// <summary>
		/// 座標に対応するバケットの番号を返す
		/// </summary>
		/// <param name="v">座標</param>
		/// <param name="origin">バケットの原点の座標</param>
		/// <param name="count">バケットの数</param>
		/// <returns>範囲内に収めたバケットの番号を返す</returns>
		private int BucketIndex(int v, int origin, int count)
		{
			long index = ((long)v - origin) / bucketSize;
			if (index < 0) return 0;
			if (index >= count) return count - 1;
			return (int)index;
		}

		private const int MAX_BUCKET_COUNT_1D = 2000;

		private List<AutoRouteShape>[] buckets;
		private int bucketSize;
		private int originX;
		private int originY;
		private int nx;
		private int ny;
		private int stamp;
	}
}
