using System;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.HtmlControls;
using System.Web.UI.WebControls;
using System.IO;
using System.Data.SqlClient;
using System.Text;

public partial class Masters_ADD_Dashboard1 : System.Web.UI.Page
{
    #region general
    private readonly DatabaseAccessLayer DL_DBAccess = new DatabaseAccessLayer();
    private readonly DataTable dtFilter = new DataTable();
    private readonly DataTable dtStoreFilter = new DataTable();
    public static string right = "";
    #endregion

    #region Totals for Store Grid
    private double Qty = 0;
    private double wt = 0;
    private double amt = 0;
    #endregion

    #region Page_Load
    protected void Page_Load(object sender, EventArgs e)
    {
        // Activate menu safely
        try
        {
            object menusObj = this.Page.Master.FindControl("Menus");
            if (menusObj != null)
            {
                HtmlControl menus = (HtmlControl)menusObj;
                HtmlGenericControl home = (HtmlGenericControl)menus.FindControl("Dashboard1MV");
                HtmlGenericControl home1 = (HtmlGenericControl)menus.FindControl("Dashboard");
                if (home != null) home.Attributes["class"] = "active";
                if (home1 != null) home1.Attributes["class"] = "active";
            }
        }
        catch { }

        if (!IsPostBack)
        {
            // Load rights
            try
            {
                DataTable dtRights = CommonClasses.Execute("SELECT UR_RIGHTS FROM USER_RIGHT WHERE UR_IS_DELETE=0 AND UR_UM_CODE='" + Convert.ToInt32(Session["UserCode"]) + "' AND UR_SM_CODE='139'");
                right = (dtRights != null && dtRights.Rows.Count > 0) ? dtRights.Rows[0][0].ToString() : "0000000";
                ViewState["right"] = right;
            }
            catch { ViewState["right"] = "0000000"; }

            // Session checks
            if (string.IsNullOrEmpty(Convert.ToString(Session["CompanyId"])) && string.IsNullOrEmpty(Convert.ToString(Session["Username"])))
            {
                Response.Redirect("~/Default.aspx", false);
                return;
            }

            // Activity popup
            try
            {
                if (Convert.ToString(Session["DASHBOARD"]) == "1")
                    LoadActivity();
            }
            catch { }

            // Check print rights and load data
            try
            {
                string r = Convert.ToString(ViewState["right"]);
                if (!string.IsNullOrEmpty(r) && r.Length >= 6 && CommonClasses.ValidRights(int.Parse(r.Substring(5, 1)), this, "For Print"))
                {
                    DateTime dtOpenDate = Convert.ToDateTime(Session["CompanyOpeningDate"]);
                    DateTime dtCloseDate = Convert.ToDateTime(Session["CompanyClosingDate"]);
                    txtFromDate.Text = dtOpenDate.ToString("dd MMM yyyy");
                    txtToDate.Text = dtCloseDate.ToString("dd MMM yyyy");
                    txtFromDate.Attributes.Add("readonly", "readonly");
                    txtToDate.Attributes.Add("readonly", "readonly");

                    // LoadFilter();
                    LoadData();
                    //  LoadFilterStore();
                    LoadStoreData();
                    LoadTotSale();
                     LoadTotPurchase();
                    LoadTotSubContractor();
                     LoadRawMaterial();
                }
                else
                {
                    StockValuation.Visible = false;
                }
            }
            catch { StockValuation.Visible = false; }
        }
    }
    #endregion Page_Load

    #region LoadFilter
    public void LoadFilter()
    {
        dtFilter.Clear();

        if (dtFilter.Columns.Count == 0)
        {
            dtFilter.Columns.Add(new DataColumn("I_CAT_CODE", typeof(string)));
            dtFilter.Columns.Add(new DataColumn("I_CAT_NAME", typeof(string)));
            dtFilter.Columns.Add(new DataColumn("VALUE", typeof(string)));

            dtFilter.Rows.Add(dtFilter.NewRow());
            //dgDashboard.DataSource = dtFilter;
            //dgDashboard.DataBind();
            //dgDashboard.Enabled = false;
        }
    }
    #endregion LoadFilter

    #region LoadStoreData
    public void LoadStoreData()
    {
        try
        {
            SqlParameter[] par1 = new SqlParameter[3];
            par1[0] = new SqlParameter("@CompanyId", Convert.ToString(Session["CompanyId"]));
            par1[1] = new SqlParameter("@OpeningDate", Convert.ToDateTime(Session["CompanyOpeningDate"]).ToString("dd/MMM/yyyy"));
            par1[2] = new SqlParameter("@ClosingDate", Convert.ToDateTime(Session["CompanyClosingDate"]).ToString("dd/MMM/yyyy"));

            DataTable dtLoadStock = DL_DBAccess.SelectData("LoadStore", par1) ?? new DataTable();

            //dgStoreWiseStock.DataSource = dtLoadStock;
            //dgStoreWiseStock.DataBind();
            //dgStoreWiseStock.Enabled = false;

            // compute totals safely


            dtLoadStock.Columns["STORE_NAME"].SetOrdinal(0);           // First column
            dtLoadStock.Columns["QTY"].SetOrdinal(1);
            dtLoadStock.Columns["INWARD_WT"].SetOrdinal(1);
            dtLoadStock.Columns["INWARD_AMT"].SetOrdinal(1); // Second column
            dtLoadStock.Columns["STORE_NAME"].ColumnName = "Store Name";
            dtLoadStock.Columns["QTY"].ColumnName = "total Qty";
            dtLoadStock.Columns["INWARD_WT"].ColumnName = "Tonnage (Tons)";
            dtLoadStock.Columns["INWARD_AMT"].ColumnName = "Amount (Lacs)";

            dtLoadStock.Columns.Remove("SRNO");
            dgStoreWiseStock.InnerHtml = ConvertDataTableToHTML(dtLoadStock);



        }
        catch { }
    }
    #endregion LoadStoreData

    #region LoadRawMaterial
    public void LoadRawMaterial()
    {
        try
        {
            DataTable dtLoadStock = CommonClasses.Execute("SELECT ROUND(SUM(STL_DOC_QTY)/1000,2) AS STOCK FROM ITEM_MASTER,STOCK_LEDGER where I_CAT_CODE=-2147483635 AND STL_I_CODE=I_CODE AND ITEM_MASTER.ES_DELETE=0 ");
            if (dtLoadStock != null && dtLoadStock.Rows.Count > 0)
            {
                double stock = 0;
                try { stock = Convert.ToDouble(dtLoadStock.Rows[0]["STOCK"]); }
                catch { stock = 0; }
                // You can display in UI if needed: lblrawMaterial.Text = stock.ToString();
            }
        }
        catch { }
    }
    #endregion LoadRawMaterial

    #region LoadFilterStore
    public void LoadFilterStore()
    {
        dtStoreFilter.Clear();

        if (dtStoreFilter.Columns.Count == 0)
        {
            dtStoreFilter.Columns.Add(new DataColumn("STORE_NAME", typeof(string)));
            dtStoreFilter.Columns.Add(new DataColumn("QTY", typeof(string)));
            dtStoreFilter.Columns.Add(new DataColumn("INWARD_WT", typeof(string)));
            dtStoreFilter.Columns.Add(new DataColumn("INWARD_AMT", typeof(string)));

            dtStoreFilter.Rows.Add("Total", "0", "0", "0");
            //dgStoreWiseStock.DataSource = dtStoreFilter;
            //dgStoreWiseStock.DataBind();
            //dgStoreWiseStock.Enabled = false;
        }
    }
    #endregion LoadFilterStore

    #region GridView1_RowDataBound
    protected void GridView1_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        // this is attached to dgStoreWiseStock as OnRowDataBound in markup
        try
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                Label lblQty = (Label)e.Row.FindControl("lblQTY");
                Label lblwt = (Label)e.Row.FindControl("lblINWARD_WT");
                Label lblamt = (Label)e.Row.FindControl("lblINWARD_AMT");

                double price = 0, stock = 0, stock1 = 0;
                double.TryParse(lblQty != null ? lblQty.Text : "0", out price);
                double.TryParse(lblwt != null ? lblwt.Text : "0", out stock);
                double.TryParse(lblamt != null ? lblamt.Text : "0", out stock1);

                Qty += price;
                wt += stock;
                amt += stock1;
            }

            if (e.Row.RowType == DataControlRowType.Footer)
            {
                Label lblTOTQTY = (Label)e.Row.FindControl("lblTOTQTY");
                Label lblTOTWT = (Label)e.Row.FindControl("lblTOTWT");
                Label lblTOTAMT = (Label)e.Row.FindControl("lblTOTAMT");

                if (lblTOTQTY != null) lblTOTQTY.Text = Qty.ToString();
                if (lblTOTWT != null) lblTOTWT.Text = wt.ToString();
                if (lblTOTAMT != null) lblTOTAMT.Text = amt.ToString();
            }
        }
        catch { }
    }
    #endregion GridView1_RowDataBound


    public string ConvertDataTableToHTML(DataTable dt)
    {
        if (dt == null || dt.Rows.Count == 0)
            return "<b>No Data Found.</b>";

        StringBuilder sb = new StringBuilder();

        sb.Append(" <table  border=1 cellpadding=5 cellspacing=0 width=100 style=width:100%;border-collapse:collapse;font-family:Arial;font-size:13px;border:2px solid #444;>");

        sb.Append("<tr style='border:1px solid #000;font-weight:bold;background:#FFFF99;'>");

        foreach (DataColumn col in dt.Columns)
        {
            sb.Append("<th  style=border:1px solid #000;font-weight:bold;background:#FFFF99;color:#fff;padding:8px;> ");
            sb.Append(col.ColumnName);
            sb.Append("</th>");
        }

        sb.Append("</tr>");


        // Store totals
        decimal[] totals = new decimal[dt.Columns.Count];
        bool[] isNumeric = new bool[dt.Columns.Count];

        // Find numeric columns
        for (int i = 0; i < dt.Columns.Count; i++)
        {
            Type t = dt.Columns[i].DataType;

            isNumeric[i] = t == typeof(int) ||
                           t == typeof(long) ||
                           t == typeof(short) ||
                           t == typeof(decimal) ||
                           t == typeof(double) ||
                           t == typeof(float);
        }

        // Data rows
        foreach (DataRow dr in dt.Rows)
        {
            sb.Append("<trstyle='font-weight:bold;background:#FFFF99;'>");

            for (int i = 0; i < dt.Columns.Count; i++)
            {
                string value = dr[i].ToString();

                sb.Append("<td style='border:1px solid #000;padding:5px;font-weight:bold;background:#FFFF99;");
                if (isNumeric[i])
                    sb.Append("text-align:right;");
                sb.Append("'>");
                sb.Append(value);
                sb.Append("</td>");

                if (isNumeric[i] && dr[i] != DBNull.Value)
                {
                    decimal val;
                    if (decimal.TryParse(dr[i].ToString(), out val))
                        totals[i] += val;
                }
            }

            sb.Append("</tr>");
        }

        // Total Row
        sb.Append("<tr style='font-weight:bold;background:#FFFF99;'>");

        for (int i = 0; i < dt.Columns.Count; i++)
        {
            sb.Append("<td style='border:1px solid #000;padding:5px;font-weight:bold;background:#FFFF99;");

            if (isNumeric[i])
                sb.Append("text-align:right;'>");
            else
                sb.Append("'>");

            if (i == 0)
                sb.Append("Total");
            else if (isNumeric[i])
                sb.Append(totals[i].ToString("N2"));

            sb.Append("</td>");
        }

        sb.Append("</tr>");

        sb.Append("</table>");

        return sb.ToString();
    }
    #region LoadData
    public void LoadData()
    {
        try
        {
            SqlParameter[] par1 = new SqlParameter[3];
            par1[0] = new SqlParameter("@CompanyId", Convert.ToString(Session["CompanyId"]));
            par1[1] = new SqlParameter("@OpeningDate", Convert.ToDateTime(Session["CompanyOpeningDate"]).ToString("dd/MMM/yyyy"));
            par1[2] = new SqlParameter("@ClosingDate", Convert.ToDateTime(Session["CompanyClosingDate"]).ToString("dd/MMM/yyyy"));

            DataTable dtLoadStock = DL_DBAccess.SelectData("LoadCategory", par1) ?? new DataTable();
            dtLoadStock.Columns["I_CAT_NAME"].SetOrdinal(0);           // First column
            dtLoadStock.Columns["VALUE"].SetOrdinal(1);    // Second column
            dtLoadStock.Columns["I_CAT_NAME"].ColumnName = "Category";
            dtLoadStock.Columns["VALUE"].ColumnName = "Value (Lacs)";

            dtLoadStock.Columns.Remove("ABC");
            //dtLoadStock.Columns.Remove("I_CAT_CODE");
            divReport.InnerHtml = ConvertDataTableToHTML(dtLoadStock);
            //dgDashboard.DataSource = dtLoadStock;
            //dgDashboard.DataBind();
            //dgDashboard.Enabled = false;
        }
        catch { }
    }
    #endregion LoadData

    #region txtFromDate_TextChanged
    protected void txtFromDate_TextChanged(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrEmpty(txtFromDate.Text) || string.IsNullOrEmpty(txtToDate.Text)) return;

            DateTime fdate = Convert.ToDateTime(txtFromDate.Text);
            DateTime todate = Convert.ToDateTime(txtToDate.Text);

            if (fdate > todate)
            {
                PanelMsg.Visible = true;
                lblmsg.Text = "From Date should be less than equal to To Date";
                ScriptManager.RegisterStartupScript(this, GetType(), "displayalertmessage", "Showalert();", true);
                txtFromDate.Text = DateTime.Today.ToString("dd MMM yyyy");
                txtFromDate.Focus();
                return;
            }
            LoadData();
        }
        catch { }
    }
    #endregion txtFromDate_TextChanged

    #region txtToDate_TextChanged
    protected void txtToDate_TextChanged(object sender, EventArgs e)
    {
        try
        {
            if (string.IsNullOrEmpty(txtFromDate.Text) || string.IsNullOrEmpty(txtToDate.Text)) return;

            DateTime fdate = Convert.ToDateTime(txtFromDate.Text);
            DateTime todate = Convert.ToDateTime(txtToDate.Text);

            if (todate < fdate)
            {
                PanelMsg.Visible = true;
                lblmsg.Text = "To Date should be greater than equal to From Date";
                ScriptManager.RegisterStartupScript(this, GetType(), "displayalertmessage", "Showalert();", true);
                txtToDate.Text = DateTime.Today.ToString("dd MMM yyyy");
                txtToDate.Focus();
                return;
            }
            LoadData();
        }
        catch { }
    }
    #endregion txtToDate_TextChanged

    #region VerifyRenderingInServerForm
    public override void VerifyRenderingInServerForm(Control control)
    {
        // required for exporting GridView to Excel
    }
    #endregion VerifyRenderingInServerForm



    #region checkRights
    protected void checkRights(int sm_code)
    {
        try
        {
            DataTable dtRights = CommonClasses.Execute("select UR_RIGHTS from USER_RIGHT where UR_IS_DELETE=0 AND UR_UM_CODE='" + Convert.ToInt32(Session["UserCode"]) + "' and UR_SM_CODE=" + sm_code);
            right = dtRights.Rows.Count == 0 ? "0000000" : dtRights.Rows[0][0].ToString();
        }
        catch { right = "0000000"; }
    }
    #endregion checkRights

    #region btnConfirm_Click
    protected void btnConfirm_Click(object sender, EventArgs e)
    {
        try
        {
            checkRights(148);
            if (CommonClasses.ValidRights(int.Parse(right.Substring(0, 1)), this, "For Menu"))
            {
                Response.Redirect("~/Transactions/VIEW/ViewMaterialAcceptance.aspx", false);
            }
            else
            {
                return;
            }
        }
        catch { }
    }
    #endregion btnConfirm_Click

    #region LoadActivity
    private void LoadActivity()
    {
        try
        {
            // 1) Update ISSUE_MASTER_DETAIL where required (original logic preserved)
            DataTable checkExist = CommonClasses.Execute(" SELECT  DISTINCT ISSUE_MASTER.IM_CODE, 'ACCEPT FROM '+ CONVERT(VARCHAR,STORE_MASTER.STORE_NAME)+' - '+  CONVERT(VARCHAR,TOStore.STORE_NAME) AS TYPE, I_CODE,'' AS I_CODENO ,'' AS I_NAME ,STORE_MASTER.STORE_PREFIX+' '+CONVERT(VARCHAR,IM_NO) AS IM_NO  ,CONVERT(VARCHAR,IM_DATE,106) AS IM_DATE , STORE_MASTER.STORE_NAME AS [FROM_STORE_NAME] ,TOStore.STORE_NAME AS [TO_STORE_NAME],STORE_MASTER.STORE_CODE  as [FROM_STORE_CODE], TOStore.STORE_CODE AS [TO_STORE_CODE] ,0 AS TRANS_TYPE FROM   ISSUE_MASTER , ISSUE_MASTER_DETAIL , STORE_MASTER , ITEM_MASTER , STORE_MASTER AS TOStore WHERE  ISSUE_MASTER.ES_DELETE=0 AND  ISSUE_MASTER.IM_CODE = ISSUE_MASTER_DETAIL.IM_CODE AND STORE_MASTER.STORE_CODE = ISSUE_MASTER.IM_FROM_STORE  AND TOStore.STORE_CODE = ISSUE_MASTER_DETAIL.IMD_To_STORE  AND ITEM_MASTER.I_CODE = ISSUE_MASTER_DETAIL.IMD_I_CODE AND IMD_STORE_TYPE = 0  AND IM_TRANS_TYPE=1      AND ISSUE_MASTER.IM_CODE   IN  (SELECT STL_DOC_NO FROM STOCK_LEDGER where STL_DOC_NO= ISSUE_MASTER.IM_CODE  AND STL_DOC_NUMBER= IM_NO AND STL_STORE_TYPE= TOStore.STORE_CODE  AND STL_DOC_TYPE ='ACCEPT FROM '+ CONVERT(VARCHAR,STORE_MASTER.STORE_NAME)+' - '+  CONVERT(VARCHAR,TOStore.STORE_NAME)  AND STL_I_CODE=I_CODE)  ORDER BY IM_CODE DESC ");
            if (checkExist != null && checkExist.Rows.Count > 0)
            {
                for (int i = 0; i < checkExist.Rows.Count; i++)
                {
                    try
                    {
                        string imCode = Convert.ToString(checkExist.Rows[i]["IM_CODE"]);
                        string iCode = Convert.ToString(checkExist.Rows[i]["I_CODE"]);
                        string toStoreCode = Convert.ToString(checkExist.Rows[i]["TO_STORE_CODE"]);
                        CommonClasses.Execute(" UPDATE ISSUE_MASTER_DETAIL SET IMD_STORE_TYPE=1 where IM_CODE='" + imCode + "'  AND IMD_I_CODE='" + iCode + "'  AND IMD_To_STORE='" + toStoreCode + "'");
                    }
                    catch { }
                }
            }

            // 2) Update Rejection to Foundry
            DataTable checkExistRej = CommonClasses.Execute("  SELECT RTF_CODE,RTF_DOC_NO,RTF_I_CODE   FROM REJECTION_TO_FOUNDRY_MASTER where RTF_ISUSED=0 AND RTF_CODE IN (SELECT STL_DOC_NO FROM STOCK_LEDGER where  STL_DOC_NO=RTF_CODE AND STL_DOC_NUMBER=RTF_DOC_NO  AND STL_I_CODE=RTF_I_CODE  AND STL_DOC_TYPE='ACCEPT FROM Rejection Store - Main Store' AND STL_STORE_TYPE=-2147483647)");
            if (checkExistRej != null && checkExistRej.Rows.Count > 0)
            {
                for (int i = 0; i < checkExistRej.Rows.Count; i++)
                {
                    try
                    {
                        string code = Convert.ToString(checkExistRej.Rows[i]["RTF_CODE"]);
                        string docNo = Convert.ToString(checkExistRej.Rows[i]["RTF_DOC_NO"]);
                        string iCode = Convert.ToString(checkExistRej.Rows[i]["RTF_I_CODE"]);
                        CommonClasses.Execute(" UPDATE REJECTION_TO_FOUNDRY_MASTER SET RTF_ISUSED=1 where  RTF_DOC_NO='" + docNo + "'  AND  RTF_CODE='" + code + "'  AND RTF_I_CODE='" + iCode + "'   ");
                    }
                    catch { }
                }
            }

            // 3) Load activity counts (for popup)
            DataTable dt = CommonClasses.Execute("   SELECT  STORE_SRNO, STORE_NAME , COUNT(IMD_CODE) AS RECOUNT FROM ISSUE_MASTER,ISSUE_MASTER_DETAIL,USER_STORE_DETAIL,STORE_MASTER where ISSUE_MASTER.IM_CODE=ISSUE_MASTER_DETAIL.IM_CODE AND ISSUE_MASTER.ES_DELETE=0 AND ISSUE_MASTER_DETAIL.IMD_STORE_TYPE=0 AND IM_TRANS_TYPE=1 AND USER_STORE_DETAIL.STORE_CODE=IMD_To_STORE  AND USER_STORE_DETAIL.STORE_CODE=STORE_MASTER.STORE_CODE  AND UM_CODE='" + Convert.ToInt32(Session["UserCode"]) + "' GROUP BY STORE_NAME,STORE_SRNO ORDER BY STORE_SRNO");
            if (dt == null || dt.Rows.Count == 0)
            {
                //dgActivity_Task.Enabled = false;
                if (dt == null) dt = new DataTable();

                if (!dt.Columns.Contains("STORE_NAME"))
                {
                    dt.Columns.Add("STORE_NAME", typeof(string));
                }

                if (!dt.Columns.Contains("RECOUNT"))
                {
                    dt.Columns.Add("RECOUNT", typeof(string));
                }

                dt.Rows.Add(dt.NewRow());
                dt.Columns["STORE_NAME"].SetOrdinal(0);           // First column
                dt.Columns["RECOUNT"].SetOrdinal(1);    // Second column
                dt.Columns["STORE_NAME"].ColumnName = "Store Name";
                dt.Columns["RECOUNT"].ColumnName = "Count";
                dgActivity_Task.InnerHtml = ConvertDataTableToHTML(dt);
                popUpPanel5.Visible = false;
                ModalCancleConfirmation.Hide();
            }
            else
            {
                dt.Columns["STORE_NAME"].SetOrdinal(0);           // First column
                dt.Columns["RECOUNT"].SetOrdinal(1);    // Second column
                dt.Columns["STORE_NAME"].ColumnName = "Store Name";
                dt.Columns["RECOUNT"].ColumnName = "Count";

                dt.Columns.Remove("STORE_SRNO");
                dgActivity_Task.InnerHtml = ConvertDataTableToHTML(dt);
                popUpPanel5.Visible = true;
                ModalCancleConfirmation.Show();
            }

            Session["DASHBOARD"] = "0";
        }
        catch (Exception Ex)
        {
            CommonClasses.SendError("Activity Transaction - View", "LoadActivity", Ex.Message);
        }
    }
    #endregion LoadActivity

    #region dgActivity_Task_PageIndexChanging
    protected void dgActivity_Task_PageIndexChanging(object sender, GridViewPageEventArgs e)
    {
        try
        {
            //dgActivity_Task.PageIndex = e.NewPageIndex;
            popUpPanel5.Visible = true;
            ModalCancleConfirmation.Show();
            LoadActivity();
        }
        catch { }
    }
    #endregion dgActivity_Task_PageIndexChanging

    #region LoadTotSale
    private void LoadTotSale()
    {
        try
        {
            DateTime dtOpenDate = Convert.ToDateTime(Session["CompanyOpeningDate"]);
            DateTime CurrDate = DateTime.Now.Date;
            var firstDayOfMonth = new DateTime(CurrDate.Year, CurrDate.Month, 1);

            SqlParameter[] par1 = new SqlParameter[3];
            par1[0] = new SqlParameter("@CompanyId", Convert.ToString(Session["CompanyId"]));
            par1[1] = new SqlParameter("@OpeningDate", dtOpenDate.ToString("dd/MMM/yyyy"));
            par1[2] = new SqlParameter("@firtstdate", firstDayOfMonth.ToString("dd/MMM/yyyy"));
            DataTable dtTotSale = DL_DBAccess.SelectData("LoadSales", par1);


            dtTotSale.Columns["I_CAT_NAME"].SetOrdinal(0);           // First column
            dtTotSale.Columns["INM_NET_AMTYearly"].SetOrdinal(1);    // Second column
            dtTotSale.Columns["INM_NET_AMTMonthly"].SetOrdinal(2);    // Second column
            dtTotSale.Columns["INM_NET_AMTDaily"].SetOrdinal(3);    // Second column
            dtTotSale.Columns["I_CAT_NAME"].ColumnName = "Sales Category";
            dtTotSale.Columns["INM_NET_AMTYearly"].ColumnName = "Till Date";
            dtTotSale.Columns["INM_NET_AMTMonthly"].ColumnName = "Current Month";
            dtTotSale.Columns["INM_NET_AMTDaily"].ColumnName = "On Date";
            dgSales.InnerHtml = ConvertDataTableToHTML(dtTotSale);
            //if (dtTotSale != null && dtTotSale.Rows.Count > 0)
            //{
            //    dgSales.DataSource = dtTotSale;
            //    dgSales.DataBind();
            //    dgSales.Enabled = false;
            //}
        }
        catch { }
    }
    #endregion LoadTotSale

    #region dgTotSubCon_RowDataBound
    protected void dgTotSubCon_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        // left intentionally blank (original)
    }
    #endregion dgTotSubCon_RowDataBound

    #region LoadTotSubContractor
    private void LoadTotSubContractor()
    {
        try
        {
            DateTime dtOpenDate = Convert.ToDateTime(Session["CompanyOpeningDate"]);
            DateTime CurrDate = DateTime.Now.Date;
            var firstDayOfMonth = new DateTime(CurrDate.Year, CurrDate.Month, 1);

            string sql = "SELECT DISTINCT I_CODE,I_CODENO,I_NAME,ISNULL((SELECT isnull(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0) AS AMT  FROM INWARD_MASTER,INWARD_DETAIL where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWM_TYPE='OUTCUSTINV' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + firstDayOfMonth.ToString("dd MMM yyyy") + "'  and  '" + CurrDate.ToString("dd MMM yyyy") + "' ),0) AS MONTHLY,ISNULL((SELECT isnull(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0) AS AMT FROM INWARD_MASTER,INWARD_DETAIL where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWM_TYPE='OUTCUSTINV'AND IWD_I_CODE=I_CODE and IWM_DATE between '" + CurrDate.ToString("dd MMM yyyy") + "'  and  '" + CurrDate.ToString("dd MMM yyyy") + "' ),0) AS Daily,ISNULL((SELECT isnull(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0) AS AMT  FROM INWARD_MASTER,INWARD_DETAIL where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWM_TYPE='OUTCUSTINV' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + dtOpenDate.ToString("dd MMM yyyy") + "'  and  '" + CurrDate.ToString("dd MMM yyyy") + "' ),0) AS YEALY into #temp FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='OUTCUSTINV' SELECT SUM(MONTHLY) As MONTHLY,SUM(Daily) AS Daily,SUM(YEALY) AS YEALY FROM #temp DROP TABLE #temp";

            DataTable dtTotSUbContractor = CommonClasses.Execute(sql);

            if (dtTotSUbContractor != null && dtTotSUbContractor.Rows.Count > 0)
            {
                double SubConNetAmtYearly = 0;
                double SubConNetAmtDaily = 0;
                double SubConNetAmtMonthly = 0;
                if (dtTotSUbContractor.Rows[0]["YEALY"] != DBNull.Value && dtTotSUbContractor.Rows[0]["YEALY"].ToString() != "")
                    SubConNetAmtYearly = Convert.ToDouble(dtTotSUbContractor.Rows[0]["YEALY"]);
                if (dtTotSUbContractor.Rows[0]["Daily"] != DBNull.Value && dtTotSUbContractor.Rows[0]["Daily"].ToString() != "")
                    SubConNetAmtDaily = Convert.ToDouble(dtTotSUbContractor.Rows[0]["Daily"]);
                if (dtTotSUbContractor.Rows[0]["MONTHLY"] != DBNull.Value && dtTotSUbContractor.Rows[0]["MONTHLY"].ToString() != "")
                    SubConNetAmtMonthly = Convert.ToDouble(dtTotSUbContractor.Rows[0]["MONTHLY"]);

                lblTillDateNetAmtSubCon.Text = Math.Round((SubConNetAmtYearly / 100000), 2).ToString() + " Lacs";
                lblCurrMonthNetAmtSubCon.Text = Math.Round((SubConNetAmtMonthly / 100000), 2).ToString() + " Lacs";
                lblOnDateNetAmtSubCon.Text = Math.Round((SubConNetAmtDaily / 100000), 2).ToString() + " Lacs";
            }
        }
        catch { }
    }
    #endregion LoadTotSubContractor

    #region LoadTotPurchase
    private void LoadTotPurchase()
    {
        try
        {
            DateTime dtOpenDate = Convert.ToDateTime(Session["CompanyOpeningDate"]);
            DateTime CurrDate = Convert.ToDateTime(DateTime.Now.Date.ToString("dd/MMM/yyyy"));
            var firstDayOfMonth = new DateTime(CurrDate.Year, CurrDate.Month, 1);
            DateTime LastDate = Convert.ToDateTime(firstDayOfMonth).AddMonths(1).AddDays(-1);

            // The original heavy SQL (kept inline and unchanged)
            //string sql = "SELECT * INTO #temp FROM (SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635  AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   union SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635   AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  union SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635 AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  ) as RawMaterial select * INTO #TempPurchaseAssets from(SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY ,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  UNION SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT  FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND   I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  UNION SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT  FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0  AND   I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "' ) as PurchaseAsstes SELECT * INTO #TempOther from (   SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN  ( -2147483629,-2147483635) AND  IWD_I_CODE=I_CODE  AND I_CM_COMP_ID = 1 AND      INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='IWIM' and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'     UNION SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN  ( -2147483629,-2147483635) AND I_CM_COMP_ID = 1  AND  INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'      UNION SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN   ( -2147483629,-2147483635) AND I_CM_COMP_ID = 1  AND  INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   ) as Other  select * into #Total from (SELECT 0 as I_CODE,'Raw Material' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT FROM #Temp UNION SELECT 1 as I_CODE,'Asset Purchase' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT   from #TempPurchaseAssets  UNION SELECT 2 as I_CODE,'Other Purchase' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT  FROM #TempOther) as Total  select * from #Total union select 3 as I_CODE,'Total' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT from #Total DROP TABLE #Temp DROP TABLE #TempPurchaseAssets DROP TABLE  #TempOther DROP TABLE #Total";

            string sql = "SELECT * INTO #temp FROM (SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635  AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   union SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635   AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  union SELECT 0 as I_CODE ,'Raw Material' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE=-2147483635 AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  ) as RawMaterial select * INTO #TempPurchaseAssets from(SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY ,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  UNION SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT  FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND   I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'  UNION SELECT 1 as I_CODE ,'Asset Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT  FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0  AND   I_CAT_CODE=-2147483629  AND IWM_TYPE='IWIM' AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "' ) as PurchaseAsstes SELECT * INTO #TempOther from (   SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN  ( -2147483629,-2147483635) AND  IWD_I_CODE=I_CODE  AND I_CM_COMP_ID = 1 AND      INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='IWIM' and IWM_DATE between '" + Convert.ToDateTime(dtOpenDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'     UNION SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS IWD_REV_QTY_MONTH , ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN  ( -2147483629,-2147483635) AND I_CM_COMP_ID = 1  AND  INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between '" + Convert.ToDateTime(firstDayOfMonth).ToString("dd/MMM/yyyy") + "' and  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'      UNION SELECT 2 as I_CODE ,'Other Purchase' as I_CODENO ,'AS' as I_NAME , 0 AS IWD_REV_QTY ,0 AS AMT , 0 AS IWD_REV_QTY_MONTH , 0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY)/1000,2),0) AS DAILYQTY, ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY))/100000,2),0) As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER WHERE IWM_CODE=IWD_IWM_CODE AND IWM_TYPE='IWIM' AND I_CAT_CODE NOT IN   ( -2147483629,-2147483635) AND I_CM_COMP_ID = 1  AND  INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE and IWM_DATE between  '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   and   '" + Convert.ToDateTime(CurrDate).ToString("dd/MMM/yyyy") + "'   ) as Other  select * into #Total from (SELECT 0 as I_CODE,'Raw Material' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT FROM #Temp UNION SELECT 1 as I_CODE,'Asset Purchase' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT   from #TempPurchaseAssets  UNION SELECT 2 as I_CODE,'Other Purchase' as I_CODENO,'AS' as I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY, ISNULL(ROUND(SUM(AMT),2),0) AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY_MONTH),2),0) AS IWD_REV_QTY_MONTH,ISNULL(ROUND(SUM(MONTHLYAMT),2),0) As MONTHLYAMT,Isnull(Round(SUM(DAILYQTY),2),0) As DAILYQTY,ISNULL(ROUND(SUM(DAILYAMT),2),0) As DAILYAMT  FROM #TempOther) as Total  select * from #Total  DROP TABLE #Temp DROP TABLE #TempPurchaseAssets DROP TABLE  #TempOther DROP TABLE #Total";

            DataTable dtTotPurchase = CommonClasses.Execute(sql);


            dtTotPurchase.Columns["I_CODENO"].SetOrdinal(0);           // First column
            dtTotPurchase.Columns["DAILYQTY"].SetOrdinal(1);
            dtTotPurchase.Columns["DAILYAMT"].SetOrdinal(2);
            dtTotPurchase.Columns["IWD_REV_QTY_MONTH"].SetOrdinal(3);    // Second column
            dtTotPurchase.Columns["MONTHLYAMT"].SetOrdinal(4);    // Second column
            dtTotPurchase.Columns["IWD_REV_QTY"].SetOrdinal(5);
            dtTotPurchase.Columns["AMT"].SetOrdinal(6);

            dtTotPurchase.Columns["I_CODENO"].ColumnName = "Raw material";
            dtTotPurchase.Columns["DAILYQTY"].ColumnName = "On Date Qty(Tons)";
            dtTotPurchase.Columns["DAILYAMT"].ColumnName = "On Date Amt(Lacs)";
            dtTotPurchase.Columns["IWD_REV_QTY_MONTH"].ColumnName = "Current Month Qty (Tons)";
            dtTotPurchase.Columns["MONTHLYAMT"].ColumnName = "Current Month Amt(Lacs)";
            dtTotPurchase.Columns["IWD_REV_QTY"].ColumnName = "Till Date Qty(Tons)";
            dtTotPurchase.Columns["AMT"].ColumnName = "Till Date Amt(Lacs)";
            dtTotPurchase.Columns.Remove("I_CODE");

            dtTotPurchase.Columns.Remove("I_NAME");
            dgTotPurchase1.InnerHtml = ConvertDataTableToHTML(dtTotPurchase);


            //if (dtTotPurchase != null && dtTotPurchase.Rows.Count > 0)
            //{
            //    dgTotPurchase.DataSource = dtTotPurchase;
            //    dgTotPurchase.DataBind();
            //    dgTotPurchase.Enabled = false;
            //}
        }
        catch { }
    }
    #endregion LoadTotPurchase

    #region dgTotPurchase_RowDataBound
    protected void dgTotPurchase_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        try
        {
            if (e.Row.RowType != DataControlRowType.DataRow) return;

            GridView grid1 = (GridView)sender;
            int rowIndex = e.Row.RowIndex;

            object dataKey = grid1.DataKeys[rowIndex].Values["I_CODE"];
            int Icode = 0;
            try { Icode = Convert.ToInt32(dataKey); }
            catch { Icode = -1; }

            Image ImgP = e.Row.FindControl("ImgP") as Image;
            GridView dgMaterial = e.Row.FindControl("dgMaterial") as GridView;

            if (Icode == 0)
            {
                DateTime dtOpenDate = Convert.ToDateTime(Session["CompanyOpeningDate"]);
                DateTime CurrDate = Convert.ToDateTime(DateTime.Now.Date.ToString("dd/MMM/yyyy"));
                var firstDayOfMonth = new DateTime(CurrDate.Year, CurrDate.Month, 1);

                string sqlDetail = "select I_CODE,I_CODENO,I_NAME,ROUND(IWD_REV_QTY/1000,2) AS IWD_REV_QTY,ROUND(AMT/100000,2) AS AMT,ROUND(IWD_REV_QTY_MONTH/1000,2) AS IWD_REV_QTY_MONTH,ROUND(MONTHLYAMT/100000,2) AS MONTHLYAMT,ROUND(DAILYQTY/1000,2) AS DAILYQTY,ROUND(DAILYAMT/100000,2) AS DAILYAMT into #temp1 from (SELECT I_CODE,I_CODENO,I_NAME,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY ,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0)AS AMT,0 AS IWD_REV_QTY_MONTH ,0 AS MONTHLYAMT,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='IWIM' AND I_CODE IN (-2147481794,-2147479681,-2147481791,-2147481792,-2147481790) and IWM_DATE between '" + dtOpenDate.ToString("dd/MMM/yyyy") + "' and '" + CurrDate.ToString("dd/MMM/yyyy") + "' GROUP BY I_CODE,I_CODENO,I_NAME UNION SELECT I_CODE,I_CODENO,I_NAME, 0 AS IWD_REV_QTY, 0 AS AMT,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0) AS IWD_REV_QTY_MONTH ,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0) AS MONTHLYAMT ,0 AS DAILYQTY, 0 As DAILYAMT FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='IWIM' AND I_CODE IN (-2147481794,-2147479681,-2147481791,-2147481792,-2147481790) and IWM_DATE between '" + firstDayOfMonth.ToString("dd/MMM/yyyy") + "' and '" + CurrDate.ToString("dd/MMM/yyyy") + "' GROUP BY I_CODE,I_CODENO,I_NAME UNION SELECT I_CODE,I_CODENO,I_NAME, 0 AS IWD_REV_QTY, 0 AS AMT,0 AS IWD_REV_QTY_MONTH ,0 AS MONTHLYAMT,ISNULL(ROUND(SUM(IWD_REV_QTY),2),0)AS DAILYQTY ,ISNULL(ROUND(SUM((IWD_RATE * IWD_REV_QTY)),2),0) AS DAILYAMT  FROM INWARD_MASTER,INWARD_DETAIL,ITEM_MASTER where IWM_CODE=IWD_IWM_CODE AND INWARD_MASTER.ES_DELETE=0 AND IWD_I_CODE=I_CODE AND IWM_TYPE='IWIM' AND I_CODE IN (-2147481794,-2147479681,-2147481791,-2147481792,-2147481790) and IWM_DATE between '" + CurrDate.ToString("dd/MMM/yyyy") + "' and '" + CurrDate.ToString("dd/MMM/yyyy") + "' GROUP BY I_CODE,I_CODENO,I_NAME) AS AAA SELECT I_CODE,I_CODENO,I_NAME,SUM(IWD_REV_QTY) AS IWD_REV_QTY,SUM(AMT) AS AMT,SUM(IWD_REV_QTY_MONTH) AS IWD_REV_QTY_MONTH,SUM(MONTHLYAMT) AS MONTHLYAMT,SUM(DAILYQTY) AS DAILYQTY,SUM(DAILYAMT) AS DAILYAMT FROM #temp1  GROUP BY  I_CODE,I_CODENO,I_NAME DROP TABLE #temp1";

                DataTable dtMaterial = CommonClasses.Execute(sqlDetail);
                if (dtMaterial != null && dtMaterial.Rows.Count > 0)
                {
                    if (dgMaterial != null)
                    {
                        dgMaterial.DataSource = dtMaterial;
                        dgMaterial.DataBind();
                    }
                    if (ImgP != null) ImgP.Visible = true;
                }
                else
                {
                    if (dgMaterial != null)
                    {
                        dgMaterial.DataSource = null;
                        dgMaterial.DataBind();
                    }
                    if (ImgP != null) ImgP.Visible = false;
                }
            }
            else
            {
                // no details for this row
                if (ImgP != null) ImgP.Visible = false;
                if (dgMaterial != null)
                {
                    dgMaterial.DataSource = null;
                    dgMaterial.DataBind();
                }
            }
        }
        catch (Exception)
        {
            throw;
        }
    }
    #endregion dgTotPurchase_RowDataBound

    #region dgMaterial events
    protected void dgMaterial_RowDataBound(object sender, GridViewRowEventArgs e)
    {
        // left intentionally blank (no changes)
    }

    protected void dgMaterial_RowCommand(object sender, GridViewCommandEventArgs e)
    {
        // left intentionally blank (no changes)
    }
    #endregion dgMaterial events
}
