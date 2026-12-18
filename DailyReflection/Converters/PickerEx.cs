using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;

namespace DailyReflection.Converters;

/// <summary>
/// Attached property that makes a tap on an item in the picker's looping item
/// columns select that item at once, so an OK pressed while the column is still
/// scrolling confirms the tapped value instead of the old or an intermediate
/// one (issue 78, Spec 006 §I). The handler runs on the element directly below
/// the tapped item: the item's own tap handling would otherwise queue an
/// animated scroll that has not finished when OK is pressed. Selection goes
/// through the item's public selection automation pattern. The press is never
/// consumed, and nothing is saved here: the existing OK/Cancel bindings still
/// own persistence.
/// </summary>
public static class PickerEx
{
	public static readonly DependencyProperty SelectTappedItemProperty =
		DependencyProperty.RegisterAttached(
			"SelectTappedItem",
			typeof(bool),
			typeof(PickerEx),
			new PropertyMetadata(false, OnSelectTappedItemChanged));

	private static readonly PointerEventHandler _hostPointerPressedHandler = Host_PointerPressed;

	private static readonly TappedEventHandler _itemTappedHandler = Item_Tapped;

	public static void SetSelectTappedItem(DependencyObject element, bool value)
		=> element.SetValue(SelectTappedItemProperty, value);

	public static bool GetSelectTappedItem(DependencyObject element)
		=> (bool)element.GetValue(SelectTappedItemProperty);

	private static void OnSelectTappedItemChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not UIElement host)
		{
			return;
		}

		host.RemoveHandler(UIElement.PointerPressedEvent, _hostPointerPressedHandler);
		if (e.NewValue is true)
		{
			host.AddHandler(UIElement.PointerPressedEvent, _hostPointerPressedHandler, handledEventsToo: true);
		}
	}

	private static void Host_PointerPressed(object sender, PointerRoutedEventArgs e)
	{
		if (sender is not UIElement host || !GetSelectTappedItem(host))
		{
			return;
		}

		UIElement? child = null;
		var current = e.OriginalSource as DependencyObject;
		while (current is not null && !ReferenceEquals(current, host))
		{
			if (child is not null && GetSelectionItemProvider(current) is not null)
			{
				child.Tapped -= _itemTappedHandler;
				child.Tapped += _itemTappedHandler;
				return;
			}

			child = current as UIElement;
			current = VisualTreeHelper.GetParent(current);
		}
	}

	private static void Item_Tapped(object sender, TappedRoutedEventArgs e)
	{
		if (sender is not UIElement child)
		{
			return;
		}

		child.Tapped -= _itemTappedHandler;

		// Items are recycled while a column scrolls, so resolve again from the
		// child's current parent rather than trusting the press-time lookup.
		var parent = VisualTreeHelper.GetParent(child);
		if (GetSelectionItemProvider(parent) is not { } provider || !IsOptedIn(parent))
		{
			return;
		}

		provider.Select();
		e.Handled = true;
	}

	private static ISelectionItemProvider? GetSelectionItemProvider(DependencyObject? element)
	{
		if (element is not ContentControl control)
		{
			return null;
		}

		return FrameworkElementAutomationPeer.CreatePeerForElement(control)?.GetPattern(PatternInterface.SelectionItem) as ISelectionItemProvider;
	}

	private static bool IsOptedIn(DependencyObject? element)
	{
		while (element is not null)
		{
			if (element is UIElement ui && GetSelectTappedItem(ui))
			{
				return true;
			}

			element = VisualTreeHelper.GetParent(element);
		}

		return false;
	}
}
