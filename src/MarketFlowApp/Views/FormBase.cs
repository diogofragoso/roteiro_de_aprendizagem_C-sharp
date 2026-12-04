namespace MarketFlowApp.Views;

/// <summary>Padroniza fonte, cor e posição inicial das janelas por herança.</summary>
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
