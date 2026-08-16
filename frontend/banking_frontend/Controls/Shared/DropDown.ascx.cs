using System;
using System.Collections.Generic;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace banking_frontend.Controls
{
    public partial class DropDown : System.Web.UI.UserControl
    {
        public event EventHandler SelectedIndexChanged;

        public object DataSource
        {
            get { return internalDropdown.DataSource; }
            set { internalDropdown.DataSource = value; }
        }

        public string DataTextField
        {
            get { return internalDropdown.DataTextField; }
            set { internalDropdown.DataTextField = value; }
        }

        public string DataValueField
        {
            get { return internalDropdown.DataValueField; }
            set { internalDropdown.DataValueField = value; }
        }

        public string SelectedValue
        {
            get { return internalDropdown.SelectedValue; }
            set { internalDropdown.SelectedValue = value; }
        }

        public int SelectedIndex
        {
            get { return internalDropdown.SelectedIndex; }
            set { internalDropdown.SelectedIndex = value; }
        }

        public ListItem SelectedItem
        {
            get { return internalDropdown.SelectedItem; }
        }

        public ListItemCollection Items
        {
            get { return internalDropdown.Items; }
        }

        public bool AutoPostBack
        {
            get { return internalDropdown.AutoPostBack; }
            set { internalDropdown.AutoPostBack = value; }
        }

        public string CssClass
        {
            get { return internalDropdown.CssClass; }
            set { internalDropdown.CssClass = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
        }

        public override void DataBind()
        {
            internalDropdown.DataBind();
        }

        protected void internalDropdown_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (SelectedIndexChanged != null)
            {
                SelectedIndexChanged(this, e);
            }
        }
    }
}