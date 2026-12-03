namespace MarketFlowApp.Views;

public class FormBase : Form
{
    public FormBase()
    {
        Font = new Font("Segoe UI", 10F);
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = SystemColors.Window;
        Text = "MarketFlow";
    }
}
