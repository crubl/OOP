using System.Windows;
using System.Windows.Controls;

namespace WpfApp1.ViewModels;

public class MessageTemplateSelector : DataTemplateSelector
{
    public DataTemplate? Normal { get; set; }
    public DataTemplate? Mine { get; set; }
    public DataTemplate? System { get; set; }

    public override DataTemplate? SelectTemplate(object item, DependencyObject container)
    {
        if (item is MessageVm m)
        {
            if (m.IsSystem) return System;
            if (m.IsMine) return Mine;
        }
        return Normal;
    }
}