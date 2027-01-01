using System;
using System.Collections.Generic;
using System.Text;

namespace mbe
{
	/// <summary>
	/// 自動配線の設定値
	/// </summary>
	class AutoRouteParam
	{
		/// <summary>
		/// 部品面(CMP)を表す配線層のビット
		/// </summary>
		public const int LAYER_BIT_CMP = 0x01;

		/// <summary>
		/// 半田面(SOL)を表す配線層のビット
		/// </summary>
		public const int LAYER_BIT_SOL = 0x02;

		/// <summary>
		/// ビアのドリル径の初期値
		/// </summary>
		public const int DEFAULT_VIA_DRILL = 6000;		//0.6mm

		/// <summary>
		/// ビアのパッド径の初期値
		/// </summary>
		public const int DEFAULT_VIA_PAD = 12000;		//1.2mm

		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AutoRouteParam()
		{
			clearance = MbeGapChk.MIN_GAP;
			allow45 = true;
			layerMask = LAYER_BIT_CMP | LAYER_BIT_SOL;
			useVia = false;
			noResistMask = false;
			viaDrill = DEFAULT_VIA_DRILL;
			viaPad = DEFAULT_VIA_PAD;
			keepConnections = true;
		}

		/// <summary>
		/// 配線と他の銅箔との間隔の設定と取得
		/// </summary>
		public int Clearance
		{
			get { return clearance; }
			set { clearance = Util.LimitRange(value, MbeGapChk.MIN_GAP, MbeGapChk.MAX_GAP); }
		}

		/// <summary>
		/// 45度の配線を使うかどうかの設定と取得
		/// </summary>
		public bool Allow45
		{
			get { return allow45; }
			set { allow45 = value; }
		}

		/// <summary>
		/// 配線に使う層の設定と取得
		/// </summary>
		/// <remarks>
		/// LAYER_BIT_CMPとLAYER_BIT_SOLの組み合わせ
		/// </remarks>
		public int LayerMask
		{
			get { return layerMask; }
			set { layerMask = value & (LAYER_BIT_CMP | LAYER_BIT_SOL); }
		}

		/// <summary>
		/// ビアを追加するかどうかの設定と取得
		/// </summary>
		public bool UseVia
		{
			get { return useVia; }
			set { useVia = value; }
		}

		/// <summary>
		/// 追加するビアのレジストを開けない設定と取得
		/// </summary>
		public bool NoResistMask
		{
			get { return noResistMask; }
			set { noResistMask = value; }
		}

		/// <summary>
		/// 追加するビアのドリル径の設定と取得
		/// </summary>
		public int ViaDrill
		{
			get { return viaDrill; }
			set { viaDrill = Util.LimitRange(value, MbeObjPTH.MIN_DIA, MbeObjPTH.MAX_DIA); }
		}

		/// <summary>
		/// 追加するビアのパッド径の設定と取得
		/// </summary>
		public int ViaPad
		{
			get { return viaPad; }
			set { viaPad = Util.LimitRange(value, MbeObjPTH.MIN_PAD_SIZE, MbeObjPin.MAX_PAD_SIZE); }
		}

		/// <summary>
		/// 仮配線が結んでいた接続点どうしを結ぶかどうかの設定と取得
		/// </summary>
		/// <remarks>
		/// falseのときは、ネットの接続点を最短に近い経路で結び直す
		/// </remarks>
		public bool KeepConnections
		{
			get { return keepConnections; }
			set { keepConnections = value; }
		}

		private int clearance;
		private bool allow45;
		private int layerMask;
		private bool useVia;
		private bool noResistMask;
		private int viaDrill;
		private int viaPad;
		private bool keepConnections;
	}
}
