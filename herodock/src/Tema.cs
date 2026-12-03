// Temas visuais: cada pasta em temas\<id>\ tem um tema.xaml (cores, fontes e imagens).
// A interface usa referências dinâmicas, então trocar de tema muda tudo na hora.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Markup;

namespace HeroDock
{
    internal static class Tema
    {
        private static ResourceDictionary atual;
        public static string Atual;

        public static string PastaTemas
        {
            get { return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "temas"); }
        }

        // id -> nome de exibição
        public static List<KeyValuePair<string, string>> Disponiveis()
        {
            var lista = new List<KeyValuePair<string, string>>();
            if (!Directory.Exists(PastaTemas)) return lista;
            var rx = new Regex("x:Key=\"Tema.Nome\">([^<]*)<");
            foreach (string dir in Directory.GetDirectories(PastaTemas))
            {
                string arq = Path.Combine(dir, "tema.xaml");
                if (!File.Exists(arq)) continue;
                string id = Path.GetFileName(dir);
                var m = rx.Match(File.ReadAllText(arq));
                lista.Add(new KeyValuePair<string, string>(id, m.Success ? m.Groups[1].Value : id));
            }
            lista.Sort(delegate (KeyValuePair<string, string> a, KeyValuePair<string, string> b) { return string.Compare(a.Value, b.Value, StringComparison.CurrentCultureIgnoreCase); });
            return lista;
        }

        public static bool Aplicar(string id)
        {
            string arq = Path.Combine(PastaTemas, id, "tema.xaml");
            if (!File.Exists(arq)) return false;
            try
            {
                ResourceDictionary rd;
                using (var fs = File.OpenRead(arq))
                {
                    var ctx = new ParserContext();
                    ctx.BaseUri = new Uri(arq, UriKind.Absolute);
                    rd = (ResourceDictionary)XamlReader.Load(fs, ctx);
                }
                var md = Application.Current.Resources.MergedDictionaries;
                if (atual != null) md.Remove(atual);
                md.Add(rd);
                atual = rd;
                Atual = id;
                return true;
            }
            catch (Exception ex)
            {
                Registro.Erro("Não consegui carregar o tema " + id, ex);
                return false;
            }
        }

        // Menus de contexto, separadores e dicas no visual do tema (o padrão do Windows é claro).
        public static void InstalarEstilos()
        {
            const string xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation'
                    xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style TargetType='ContextMenu'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='SnapsToDevicePixels' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Cor.Texto}'/>
    <Setter Property='FontFamily' Value='Segoe UI'/>
    <Setter Property='FontSize' Value='13'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ContextMenu'>
          <Border Background='{DynamicResource Previa.Fundo}' BorderBrush='{DynamicResource Borda}'
                  BorderThickness='1' CornerRadius='10' Padding='4' MinWidth='190'>
            <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style x:Key='{x:Static MenuItem.SeparatorStyleKey}' TargetType='Separator'>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='Separator'>
          <Border Height='1' Margin='10,4' Background='{DynamicResource Cor.Hover}'/>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='MenuItem'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Cor.Texto}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='MenuItem'>
          <Border x:Name='fundo' Background='Transparent' CornerRadius='6' Padding='8,6,12,6'>
            <Grid>
              <Grid.ColumnDefinitions>
                <ColumnDefinition Width='24'/>
                <ColumnDefinition Width='*'/>
                <ColumnDefinition Width='Auto'/>
              </Grid.ColumnDefinitions>
              <ContentPresenter x:Name='icone' ContentSource='Icon' VerticalAlignment='Center' HorizontalAlignment='Left'/>
              <TextBlock x:Name='marca' Text='&#xE73E;' FontFamily='Segoe MDL2 Assets' FontSize='12'
                         VerticalAlignment='Center' Foreground='{DynamicResource Cor.Destaque}' Visibility='Collapsed'/>
              <ContentPresenter Grid.Column='1' ContentSource='Header' RecognizesAccessKey='True' VerticalAlignment='Center'/>
              <TextBlock x:Name='seta' Grid.Column='2' Text='&#xE76C;' FontFamily='Segoe MDL2 Assets' FontSize='10'
                         Margin='14,0,0,0' VerticalAlignment='Center' Visibility='Collapsed'/>
              <Popup x:Name='PART_Popup' Placement='Right' HorizontalOffset='6' IsOpen='{TemplateBinding IsSubmenuOpen}'
                     AllowsTransparency='True' Focusable='False' PopupAnimation='Fade'>
                <Border Background='{DynamicResource Previa.Fundo}' BorderBrush='{DynamicResource Borda}'
                        BorderThickness='1' CornerRadius='10' Padding='4' MinWidth='170'>
                  <StackPanel IsItemsHost='True' KeyboardNavigation.DirectionalNavigation='Cycle'/>
                </Border>
              </Popup>
            </Grid>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property='IsChecked' Value='True'>
              <Setter TargetName='marca' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='HasItems' Value='True'>
              <Setter TargetName='seta' Property='Visibility' Value='Visible'/>
            </Trigger>
            <Trigger Property='IsHighlighted' Value='True'>
              <Setter TargetName='fundo' Property='Background' Value='{DynamicResource Cor.Hover}'/>
            </Trigger>
            <Trigger Property='IsEnabled' Value='False'>
              <Setter Property='Opacity' Value='0.45'/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>

  <Style TargetType='ToolTip'>
    <Setter Property='OverridesDefaultStyle' Value='True'/>
    <Setter Property='Foreground' Value='{DynamicResource Cor.Texto}'/>
    <Setter Property='Template'>
      <Setter.Value>
        <ControlTemplate TargetType='ToolTip'>
          <Border Background='{DynamicResource Previa.Fundo}' BorderBrush='{DynamicResource Borda}'
                  BorderThickness='1' CornerRadius='6' Padding='8,4'>
            <ContentPresenter/>
          </Border>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>";
            var rd = (ResourceDictionary)XamlReader.Parse(xaml);
            Application.Current.Resources.MergedDictionaries.Insert(0, rd);
        }
    }
}
