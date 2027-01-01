using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Text;
using System.Windows.Forms;

namespace mbe
{
	/// <summary>
	/// 自動配線の設定ダイアログ
	/// </summary>
	partial class AutoRouteForm : Form
	{
		/// <summary>
		/// コンストラクタ
		/// </summary>
		public AutoRouteForm()
		{
			param = new AutoRouteParam();
			gridPitchX = 0;
			gridPitchY = 0;
			InitializeComponent();
		}

		/// <summary>
		/// 自動配線の設定値の設定と取得
		/// </summary>
		public AutoRouteParam Param
		{
			get { return param; }
			set { param = value; }
		}

		/// <summary>
		/// 表示するグリッドの水平方向の間隔の設定と取得
		/// </summary>
		public int GridPitchX
		{
			get { return gridPitchX; }
			set { gridPitchX = value; }
		}

		/// <summary>
		/// 表示するグリッドの垂直方向の間隔の設定と取得
		/// </summary>
		public int GridPitchY
		{
			get { return gridPitchY; }
			set { gridPitchY = value; }
		}

		/// <summary>
		/// フォームのロード時の処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void FormLoad(object sender, EventArgs e)
		{
			colorTextBack = textClearance.BackColor;
			colorCheckBack = checkLayerCMP.BackColor;
			labelRangeClearance.Text = String.Format("({0:##0.0###} - {1:##0.0###}mm)", MbeGapChk.MIN_GAP / 10000.0, MbeGapChk.MAX_GAP / 10000.0);
			labelRangeViaDrill.Text = String.Format("({0:##0.0###} - {1:##0.0###}mm)", MbeObjPTH.MIN_DIA / 10000.0, MbeObjPTH.MAX_DIA / 10000.0);
			labelRangeViaPad.Text = String.Format("({0:##0.0###} - {1:##0.0###}mm)", MbeObjPTH.MIN_PAD_SIZE / 10000.0, MbeObjPin.MAX_PAD_SIZE / 10000.0);
			labelGridValue.Text = String.Format("{0:##0.0###} x {1:##0.0###}mm", gridPitchX / 10000.0, gridPitchY / 10000.0);
			SetValueToCtrl();
		}

		/// <summary>
		/// 現在の設定値をコントロールに表示する
		/// </summary>
		private void SetValueToCtrl()
		{
			textClearance.Text = String.Format("{0:##0.0###}", param.Clearance / 10000.0);
			checkAllow45.Checked = param.Allow45;
			checkKeepConnections.Checked = param.KeepConnections;
			checkLayerCMP.Checked = ((param.LayerMask & AutoRouteParam.LAYER_BIT_CMP) != 0);
			checkLayerSOL.Checked = ((param.LayerMask & AutoRouteParam.LAYER_BIT_SOL) != 0);
			checkUseVia.Checked = param.UseVia;
			checkNoResistMask.Checked = param.NoResistMask;
			textViaDrill.Text = String.Format("{0:##0.0###}", param.ViaDrill / 10000.0);
			textViaPad.Text = String.Format("{0:##0.0###}", param.ViaPad / 10000.0);
			UpdateViaCtrlEnabled();
		}

		/// <summary>
		/// ビアの入力欄の有効・無効を更新する
		/// </summary>
		private void UpdateViaCtrlEnabled()
		{
			textViaDrill.Enabled = checkUseVia.Checked;
			textViaPad.Enabled = checkUseVia.Checked;
			checkNoResistMask.Enabled = checkUseVia.Checked;
		}

		/// <summary>
		/// 入力値の検証
		/// </summary>
		/// <returns>すべての入力値が正しいときtrueを返す</returns>
		/// <remarks>
		/// 正しい入力値はparamに設定する
		/// </remarks>
		private bool CheckInputValue()
		{
			bool result = true;

			double d = LengthString.ToDouble(textClearance.Text, -1);
			int n = (int)Math.Round(d * 10000);
			param.Clearance = n;
			if (param.Clearance != n) {
				textClearance.BackColor = MbeColors.ColorInputErr;
				result = false;
			}

			param.Allow45 = checkAllow45.Checked;
			param.KeepConnections = checkKeepConnections.Checked;

			int layerMask = 0;
			if (checkLayerCMP.Checked) layerMask |= AutoRouteParam.LAYER_BIT_CMP;
			if (checkLayerSOL.Checked) layerMask |= AutoRouteParam.LAYER_BIT_SOL;
			if (layerMask == 0) {
				checkLayerCMP.BackColor = MbeColors.ColorInputErr;
				checkLayerSOL.BackColor = MbeColors.ColorInputErr;
				result = false;
			} else {
				param.LayerMask = layerMask;
			}

			param.UseVia = checkUseVia.Checked;
			param.NoResistMask = checkNoResistMask.Checked;
			if (param.UseVia) {
				d = LengthString.ToDouble(textViaDrill.Text, -1);
				n = (int)Math.Round(d * 10000);
				param.ViaDrill = n;
				bool drillOK = (param.ViaDrill == n);
				if (!drillOK) {
					textViaDrill.BackColor = MbeColors.ColorInputErr;
					result = false;
				}

				d = LengthString.ToDouble(textViaPad.Text, -1);
				n = (int)Math.Round(d * 10000);
				param.ViaPad = n;
				if (param.ViaPad != n || (drillOK && param.ViaPad <= param.ViaDrill)) {
					textViaPad.BackColor = MbeColors.ColorInputErr;
					result = false;
				}
			}

			return result;
		}

		/// <summary>
		/// OKボタンを押したときの処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void OnOK(object sender, EventArgs e)
		{
			if (!CheckInputValue()) return;
			DialogResult = DialogResult.OK;
		}

		/// <summary>
		/// 間隔の入力欄を変更したときの処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void OnTextClearanceChanged(object sender, EventArgs e)
		{
			textClearance.BackColor = colorTextBack;
		}

		/// <summary>
		/// 配線に使う層のチェックボックスを変更したときの処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void OnCheckLayerChanged(object sender, EventArgs e)
		{
			checkLayerCMP.BackColor = colorCheckBack;
			checkLayerSOL.BackColor = colorCheckBack;
		}

		/// <summary>
		/// ビアの入力欄を変更したときの処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void OnTextViaChanged(object sender, EventArgs e)
		{
			textViaDrill.BackColor = colorTextBack;
			textViaPad.BackColor = colorTextBack;
		}

		/// <summary>
		/// ビアのチェックボックスを変更したときの処理
		/// </summary>
		/// <param name="sender"></param>
		/// <param name="e"></param>
		private void OnCheckUseViaChanged(object sender, EventArgs e)
		{
			UpdateViaCtrlEnabled();
		}

		private AutoRouteParam param;
		private int gridPitchX;
		private int gridPitchY;
		private Color colorTextBack;
		private Color colorCheckBack;
	}
}
