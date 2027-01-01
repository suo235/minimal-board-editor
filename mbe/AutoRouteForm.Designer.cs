namespace mbe
{
	partial class AutoRouteForm
	{
		/// <summary>
		/// 必要なデザイナ変数です。
		/// </summary>
		private System.ComponentModel.IContainer components = null;

		/// <summary>
		/// 使用中のリソースをすべてクリーンアップします。
		/// </summary>
		/// <param name="disposing">マネージ リソースが破棄される場合 true、破棄されない場合は false です。</param>
		protected override void Dispose(bool disposing)
		{
			if (disposing && (components != null)) {
				components.Dispose();
			}
			base.Dispose(disposing);
		}

		#region Windows フォーム デザイナで生成されたコード

		/// <summary>
		/// デザイナ サポートに必要なメソッドです。このメソッドの内容を
		/// コード エディタで変更しないでください。
		/// </summary>
		private void InitializeComponent()
		{
			this.labelClearance = new System.Windows.Forms.Label();
			this.textClearance = new System.Windows.Forms.TextBox();
			this.labelClearanceUnit = new System.Windows.Forms.Label();
			this.labelRangeClearance = new System.Windows.Forms.Label();
			this.checkAllow45 = new System.Windows.Forms.CheckBox();
			this.checkKeepConnections = new System.Windows.Forms.CheckBox();
			this.labelLayer = new System.Windows.Forms.Label();
			this.checkLayerCMP = new System.Windows.Forms.CheckBox();
			this.checkLayerSOL = new System.Windows.Forms.CheckBox();
			this.labelGrid = new System.Windows.Forms.Label();
			this.labelGridValue = new System.Windows.Forms.Label();
			this.checkUseVia = new System.Windows.Forms.CheckBox();
			this.checkNoResistMask = new System.Windows.Forms.CheckBox();
			this.labelViaDrill = new System.Windows.Forms.Label();
			this.textViaDrill = new System.Windows.Forms.TextBox();
			this.labelViaDrillUnit = new System.Windows.Forms.Label();
			this.labelRangeViaDrill = new System.Windows.Forms.Label();
			this.labelViaPad = new System.Windows.Forms.Label();
			this.textViaPad = new System.Windows.Forms.TextBox();
			this.labelViaPadUnit = new System.Windows.Forms.Label();
			this.labelRangeViaPad = new System.Windows.Forms.Label();
			this.IDOK = new System.Windows.Forms.Button();
			this.IDCANCEL = new System.Windows.Forms.Button();
			this.SuspendLayout();
			// 
			// labelClearance
			// 
			this.labelClearance.AutoSize = true;
			this.labelClearance.Location = new System.Drawing.Point(8, 16);
			this.labelClearance.Name = "labelClearance";
			this.labelClearance.Size = new System.Drawing.Size(54, 12);
			this.labelClearance.TabIndex = 2;
			this.labelClearance.Text = "Clearance";
			// 
			// textClearance
			// 
			this.textClearance.Location = new System.Drawing.Point(88, 8);
			this.textClearance.Name = "textClearance";
			this.textClearance.Size = new System.Drawing.Size(64, 19);
			this.textClearance.TabIndex = 3;
			this.textClearance.TextChanged += new System.EventHandler(this.OnTextClearanceChanged);
			// 
			// labelClearanceUnit
			// 
			this.labelClearanceUnit.AutoSize = true;
			this.labelClearanceUnit.Location = new System.Drawing.Point(152, 16);
			this.labelClearanceUnit.Name = "labelClearanceUnit";
			this.labelClearanceUnit.Size = new System.Drawing.Size(23, 12);
			this.labelClearanceUnit.TabIndex = 4;
			this.labelClearanceUnit.Text = "mm";
			// 
			// labelRangeClearance
			// 
			this.labelRangeClearance.AutoSize = true;
			this.labelRangeClearance.Location = new System.Drawing.Point(184, 16);
			this.labelRangeClearance.Name = "labelRangeClearance";
			this.labelRangeClearance.Size = new System.Drawing.Size(89, 12);
			this.labelRangeClearance.TabIndex = 5;
			this.labelRangeClearance.Text = "rangeClearance";
			// 
			// checkAllow45
			// 
			this.checkAllow45.AutoSize = true;
			this.checkAllow45.Location = new System.Drawing.Point(8, 40);
			this.checkAllow45.Name = "checkAllow45";
			this.checkAllow45.Size = new System.Drawing.Size(114, 16);
			this.checkAllow45.TabIndex = 6;
			this.checkAllow45.Text = "Use 45 degree lines";
			this.checkAllow45.UseVisualStyleBackColor = true;
			// 
			// checkKeepConnections
			// 
			this.checkKeepConnections.AutoSize = true;
			this.checkKeepConnections.Location = new System.Drawing.Point(8, 64);
			this.checkKeepConnections.Name = "checkKeepConnections";
			this.checkKeepConnections.Size = new System.Drawing.Size(155, 16);
			this.checkKeepConnections.TabIndex = 7;
			this.checkKeepConnections.Text = "Keep original connections";
			this.checkKeepConnections.UseVisualStyleBackColor = true;
			// 
			// labelLayer
			// 
			this.labelLayer.AutoSize = true;
			this.labelLayer.Location = new System.Drawing.Point(8, 92);
			this.labelLayer.Name = "labelLayer";
			this.labelLayer.Size = new System.Drawing.Size(39, 12);
			this.labelLayer.TabIndex = 8;
			this.labelLayer.Text = "Layers";
			// 
			// checkLayerCMP
			// 
			this.checkLayerCMP.AutoSize = true;
			this.checkLayerCMP.Location = new System.Drawing.Point(88, 90);
			this.checkLayerCMP.Name = "checkLayerCMP";
			this.checkLayerCMP.Size = new System.Drawing.Size(46, 16);
			this.checkLayerCMP.TabIndex = 9;
			this.checkLayerCMP.Text = "CMP";
			this.checkLayerCMP.UseVisualStyleBackColor = true;
			this.checkLayerCMP.CheckedChanged += new System.EventHandler(this.OnCheckLayerChanged);
			// 
			// checkLayerSOL
			// 
			this.checkLayerSOL.AutoSize = true;
			this.checkLayerSOL.Location = new System.Drawing.Point(152, 90);
			this.checkLayerSOL.Name = "checkLayerSOL";
			this.checkLayerSOL.Size = new System.Drawing.Size(45, 16);
			this.checkLayerSOL.TabIndex = 10;
			this.checkLayerSOL.Text = "SOL";
			this.checkLayerSOL.UseVisualStyleBackColor = true;
			this.checkLayerSOL.CheckedChanged += new System.EventHandler(this.OnCheckLayerChanged);
			// 
			// labelGrid
			// 
			this.labelGrid.AutoSize = true;
			this.labelGrid.Location = new System.Drawing.Point(8, 116);
			this.labelGrid.Name = "labelGrid";
			this.labelGrid.Size = new System.Drawing.Size(27, 12);
			this.labelGrid.TabIndex = 11;
			this.labelGrid.Text = "Grid";
			// 
			// labelGridValue
			// 
			this.labelGridValue.AutoSize = true;
			this.labelGridValue.Location = new System.Drawing.Point(88, 116);
			this.labelGridValue.Name = "labelGridValue";
			this.labelGridValue.Size = new System.Drawing.Size(53, 12);
			this.labelGridValue.TabIndex = 12;
			this.labelGridValue.Text = "gridValue";
			// 
			// checkUseVia
			// 
			this.checkUseVia.AutoSize = true;
			this.checkUseVia.Location = new System.Drawing.Point(8, 140);
			this.checkUseVia.Name = "checkUseVia";
			this.checkUseVia.Size = new System.Drawing.Size(67, 16);
			this.checkUseVia.TabIndex = 13;
			this.checkUseVia.Text = "Add vias";
			this.checkUseVia.UseVisualStyleBackColor = true;
			this.checkUseVia.CheckedChanged += new System.EventHandler(this.OnCheckUseViaChanged);
			//
			// checkNoResistMask
			//
			this.checkNoResistMask.AutoSize = true;
			this.checkNoResistMask.Location = new System.Drawing.Point(88, 140);
			this.checkNoResistMask.Name = "checkNoResistMask";
			this.checkNoResistMask.Size = new System.Drawing.Size(106, 16);
			this.checkNoResistMask.TabIndex = 14;
			this.checkNoResistMask.Text = "No Resist mask";
			this.checkNoResistMask.UseVisualStyleBackColor = true;
			// 
			// labelViaDrill
			// 
			this.labelViaDrill.AutoSize = true;
			this.labelViaDrill.Location = new System.Drawing.Point(24, 168);
			this.labelViaDrill.Name = "labelViaDrill";
			this.labelViaDrill.Size = new System.Drawing.Size(28, 12);
			this.labelViaDrill.TabIndex = 15;
			this.labelViaDrill.Text = "Drill";
			// 
			// textViaDrill
			// 
			this.textViaDrill.Location = new System.Drawing.Point(88, 160);
			this.textViaDrill.Name = "textViaDrill";
			this.textViaDrill.Size = new System.Drawing.Size(64, 19);
			this.textViaDrill.TabIndex = 16;
			this.textViaDrill.TextChanged += new System.EventHandler(this.OnTextViaChanged);
			// 
			// labelViaDrillUnit
			// 
			this.labelViaDrillUnit.AutoSize = true;
			this.labelViaDrillUnit.Location = new System.Drawing.Point(152, 168);
			this.labelViaDrillUnit.Name = "labelViaDrillUnit";
			this.labelViaDrillUnit.Size = new System.Drawing.Size(23, 12);
			this.labelViaDrillUnit.TabIndex = 17;
			this.labelViaDrillUnit.Text = "mm";
			// 
			// labelRangeViaDrill
			// 
			this.labelRangeViaDrill.AutoSize = true;
			this.labelRangeViaDrill.Location = new System.Drawing.Point(184, 168);
			this.labelRangeViaDrill.Name = "labelRangeViaDrill";
			this.labelRangeViaDrill.Size = new System.Drawing.Size(80, 12);
			this.labelRangeViaDrill.TabIndex = 18;
			this.labelRangeViaDrill.Text = "rangeViaDrill";
			// 
			// labelViaPad
			// 
			this.labelViaPad.AutoSize = true;
			this.labelViaPad.Location = new System.Drawing.Point(24, 192);
			this.labelViaPad.Name = "labelViaPad";
			this.labelViaPad.Size = new System.Drawing.Size(24, 12);
			this.labelViaPad.TabIndex = 19;
			this.labelViaPad.Text = "Pad";
			// 
			// textViaPad
			// 
			this.textViaPad.Location = new System.Drawing.Point(88, 184);
			this.textViaPad.Name = "textViaPad";
			this.textViaPad.Size = new System.Drawing.Size(64, 19);
			this.textViaPad.TabIndex = 20;
			this.textViaPad.TextChanged += new System.EventHandler(this.OnTextViaChanged);
			// 
			// labelViaPadUnit
			// 
			this.labelViaPadUnit.AutoSize = true;
			this.labelViaPadUnit.Location = new System.Drawing.Point(152, 192);
			this.labelViaPadUnit.Name = "labelViaPadUnit";
			this.labelViaPadUnit.Size = new System.Drawing.Size(23, 12);
			this.labelViaPadUnit.TabIndex = 21;
			this.labelViaPadUnit.Text = "mm";
			// 
			// labelRangeViaPad
			// 
			this.labelRangeViaPad.AutoSize = true;
			this.labelRangeViaPad.Location = new System.Drawing.Point(184, 192);
			this.labelRangeViaPad.Name = "labelRangeViaPad";
			this.labelRangeViaPad.Size = new System.Drawing.Size(76, 12);
			this.labelRangeViaPad.TabIndex = 22;
			this.labelRangeViaPad.Text = "rangeViaPad";
			// 
			// IDOK
			// 
			this.IDOK.Location = new System.Drawing.Point(144, 216);
			this.IDOK.Name = "IDOK";
			this.IDOK.Size = new System.Drawing.Size(75, 23);
			this.IDOK.TabIndex = 0;
			this.IDOK.Text = "OK";
			this.IDOK.UseVisualStyleBackColor = true;
			this.IDOK.Click += new System.EventHandler(this.OnOK);
			// 
			// IDCANCEL
			// 
			this.IDCANCEL.DialogResult = System.Windows.Forms.DialogResult.Cancel;
			this.IDCANCEL.Location = new System.Drawing.Point(232, 216);
			this.IDCANCEL.Name = "IDCANCEL";
			this.IDCANCEL.Size = new System.Drawing.Size(75, 23);
			this.IDCANCEL.TabIndex = 1;
			this.IDCANCEL.Text = "Cancel";
			this.IDCANCEL.UseVisualStyleBackColor = true;
			// 
			// AutoRouteForm
			// 
			this.AcceptButton = this.IDOK;
			this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
			this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
			this.CancelButton = this.IDCANCEL;
			this.ClientSize = new System.Drawing.Size(314, 246);
			this.Controls.Add(this.labelRangeViaPad);
			this.Controls.Add(this.labelViaPadUnit);
			this.Controls.Add(this.textViaPad);
			this.Controls.Add(this.labelViaPad);
			this.Controls.Add(this.labelRangeViaDrill);
			this.Controls.Add(this.labelViaDrillUnit);
			this.Controls.Add(this.textViaDrill);
			this.Controls.Add(this.labelViaDrill);
			this.Controls.Add(this.checkNoResistMask);
			this.Controls.Add(this.checkUseVia);
			this.Controls.Add(this.labelGridValue);
			this.Controls.Add(this.labelGrid);
			this.Controls.Add(this.checkLayerSOL);
			this.Controls.Add(this.checkLayerCMP);
			this.Controls.Add(this.labelLayer);
			this.Controls.Add(this.checkKeepConnections);
			this.Controls.Add(this.checkAllow45);
			this.Controls.Add(this.labelRangeClearance);
			this.Controls.Add(this.labelClearanceUnit);
			this.Controls.Add(this.textClearance);
			this.Controls.Add(this.labelClearance);
			this.Controls.Add(this.IDCANCEL);
			this.Controls.Add(this.IDOK);
			this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedDialog;
			this.MaximizeBox = false;
			this.MinimizeBox = false;
			this.Name = "AutoRouteForm";
			this.ShowIcon = false;
			this.ShowInTaskbar = false;
			this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
			this.Text = "Auto route";
			this.Load += new System.EventHandler(this.FormLoad);
			this.ResumeLayout(false);
			this.PerformLayout();

		}

		#endregion

		private System.Windows.Forms.Label labelClearance;
		private System.Windows.Forms.TextBox textClearance;
		private System.Windows.Forms.Label labelClearanceUnit;
		private System.Windows.Forms.Label labelRangeClearance;
		private System.Windows.Forms.CheckBox checkAllow45;
		private System.Windows.Forms.CheckBox checkKeepConnections;
		private System.Windows.Forms.Label labelLayer;
		private System.Windows.Forms.CheckBox checkLayerCMP;
		private System.Windows.Forms.CheckBox checkLayerSOL;
		private System.Windows.Forms.Label labelGrid;
		private System.Windows.Forms.Label labelGridValue;
		private System.Windows.Forms.CheckBox checkUseVia;
		private System.Windows.Forms.CheckBox checkNoResistMask;
		private System.Windows.Forms.Label labelViaDrill;
		private System.Windows.Forms.TextBox textViaDrill;
		private System.Windows.Forms.Label labelViaDrillUnit;
		private System.Windows.Forms.Label labelRangeViaDrill;
		private System.Windows.Forms.Label labelViaPad;
		private System.Windows.Forms.TextBox textViaPad;
		private System.Windows.Forms.Label labelViaPadUnit;
		private System.Windows.Forms.Label labelRangeViaPad;
		private System.Windows.Forms.Button IDOK;
		private System.Windows.Forms.Button IDCANCEL;
	}
}
