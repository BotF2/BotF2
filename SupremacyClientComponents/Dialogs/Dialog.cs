// File:DialogBase.cs
//
// Copyright (c) 2009 Mike Strobel
//
// This source code is subject to the terms of the Microsoft Reciprocal License (Ms-RL).
// For details, see <http://www.opensource.org/licenses/ms-rl.html>.
//
// All other rights reserved.

using Microsoft.Practices.Composite.Regions;
using Microsoft.Practices.ServiceLocation;
using Supremacy.Utility;
using System;
using System.Collections.Specialized;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace Supremacy.Client.Dialogs
{
    public interface IDialog
    {
        bool? DialogResult { get; set; }
        string Header { get; set; }
        string SubHeader { get; set; }
        bool IsOpen { get; }
        bool IsModal { get; set; }
        bool IsActive { get; }
        bool ShowActivated { get; }
        bool HasBorder { get; }
        void Activate();
        void Show();
        void Close();
    }

    public class CancelRoutedEventArgs : RoutedEventArgs
    {
        public bool Cancel { get; set; }
        public CancelRoutedEventArgs() { }
        public CancelRoutedEventArgs(RoutedEvent routedEvent) : base(routedEvent) { }
        public CancelRoutedEventArgs(RoutedEvent routedEvent, object source) : base(routedEvent, source) { }
    }

    public delegate void CancelRoutedEventHandler(object sender, CanExecuteRoutedEventArgs e);

    public class Dialog : ContentControl, IDialog, IWeakEventListener
    {
        public static readonly RoutedCommand SetDialogResultCommand;
        public static readonly RoutedEvent ActivatedEvent;
        public static readonly RoutedEvent DeactivatedEvent;
        public static readonly RoutedEvent ClosingEvent;
        public static readonly RoutedEvent ClosedEvent;

        private static IRegionManager _rootRegionManager;

        private bool _isClosing;
        private bool _showingAsDialog;
        private bool? _dialogResult;

        private bool _settingFocus;
        private bool _setFocusOnContent;
        private bool _isFocusActivating;
        private DispatcherFrame _dispatcherFrame;

        #region Constructors and Finalizers
        static Dialog()
        {
            SetDialogResultCommand = new RoutedCommand("SetDialogResult", typeof(Dialog));

            ActivatedEvent = EventManager.RegisterRoutedEvent(
                "Activated",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(Dialog));

            DeactivatedEvent = EventManager.RegisterRoutedEvent(
                "Deactivated",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(Dialog));

            ClosingEvent = EventManager.RegisterRoutedEvent(
                "Closing",
                RoutingStrategy.Bubble,
                typeof(CancelRoutedEventHandler),
                typeof(Dialog));

            ClosedEvent = EventManager.RegisterRoutedEvent(
                "Closed",
                RoutingStrategy.Bubble,
                typeof(RoutedEventHandler),
                typeof(Dialog));

            DefaultStyleKeyProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(typeof(Dialog)));

            HorizontalContentAlignmentProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(HorizontalAlignment.Stretch));

            VerticalContentAlignmentProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(VerticalAlignment.Stretch));

            HorizontalAlignmentProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(HorizontalAlignment.Center));

            VerticalAlignmentProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(VerticalAlignment.Center));

            FocusManager.IsFocusScopeProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(
                    null,
                    (o, value) => true));

            IsTabStopProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(false));

            KeyboardNavigation.DirectionalNavigationProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));

            KeyboardNavigation.TabNavigationProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));

            KeyboardNavigation.ControlTabNavigationProperty.OverrideMetadata(
                typeof(Dialog),
                new FrameworkPropertyMetadata(KeyboardNavigationMode.Cycle));

            EventManager.RegisterClassHandler(
                typeof(UIElement),
                AccessKeyManager.AccessKeyPressedEvent,
                new AccessKeyPressedEventHandler(OnAccessKeyPressed));

            RoutedCommand dialogCancelCommand = GetDialogCancelCommand();
            if (dialogCancelCommand != null)
            {
                CommandManager.RegisterClassCommandBinding(
                    typeof(Dialog),
                    new CommandBinding(dialogCancelCommand, ExecuteDialogCancelCommand, CanExecuteDialogCancelCommand));
            }
        }

        private static void CanExecuteDialogCancelCommand(object sender, CanExecuteRoutedEventArgs e)
        {
            e.CanExecute = ((Dialog)sender).AllowCancel;
        }

        private static void ExecuteDialogCancelCommand(object sender, ExecutedRoutedEventArgs args)
        {
            ((Dialog)sender).OnDialogCancelCommand();
        }

        private static RoutedCommand GetDialogCancelCommand()
        {
            try
            {
                RuntimeHelpers.RunClassConstructor(typeof(Window).TypeHandle);

                FieldInfo windowDialogCancelCommandField = typeof(Window).GetField(
                    "DialogCancelCommand",
                    BindingFlags.Static | BindingFlags.NonPublic);

                if (windowDialogCancelCommandField == null)
                {
                    return null;
                }

                return windowDialogCancelCommandField.GetValue(null) as RoutedCommand;
            }
            catch (Exception e)
            {
                GameLog.Client.General.Error(e);
            }

            return null;
        }

        public Dialog()
        {
            if (!Designer.IsInDesignMode)
            {
                if (_rootRegionManager == null)
                {
                    _rootRegionManager = ServiceLocator.Current.GetInstance<IRegionManager>();
                }
            }

            _ = CommandBindings.Add(
                new CommandBinding(
                    SetDialogResultCommand,
                    (s, a) => DialogResult = (bool?)new NullableBoolConverter().ConvertFrom(a.Parameter),
                    (s, a) => a.CanExecute = _showingAsDialog));

            _ = InputBindings.Add(
                new KeyBinding(
                    GetDialogCancelCommand(),
                    Key.Escape,
                    ModifierKeys.None));

            FocusManager.SetIsFocusScope(this, true);
        }
        #endregion

        #region Events
        public event RoutedEventHandler Activated
        {
            add { AddHandler(ActivatedEvent, value); }
            remove { RemoveHandler(ActivatedEvent, value); }
        }
        #endregion

        #region Properties and Indexers
        protected IRegion DialogRegion { get; private set; }
        protected IRegionManager DialogRegionManager { get; private set; }
        #endregion

        #region Routed Event Handlers
        private static void OnAccessKeyPressed(object sender, AccessKeyPressedEventArgs e)
        {
            if (e.Handled || (e.Scope != null))
            {
                return;
            }

            Dialog dialog = sender as Dialog;

            if (dialog == null)
            {
                if (sender is DependencyObject senderElement)
                {
                    Dialog target = _rootRegionManager.Regions[ClientRegions.ModalDialogs].ActiveViews.OfType<Dialog>().FirstOrDefault()
                                 ?? _rootRegionManager.Regions[ClientRegions.ModelessDialogs].ActiveViews.OfType<Dialog>().FirstOrDefault();
                    if (target == null)
                    {
                        return;
                    }

                    dialog = senderElement.FindVisualAncestorByType<Dialog>();
                    if ((dialog == null) || (dialog != target))
                    {
                        e.Scope = target;
                        e.Handled = true;
                        return;
                    }
                }
            }
            else
            {
                dialog = (Dialog)sender;
            }

            if ((dialog == null) || dialog.IsActive)
            {
                return;
            }

            e.Scope = dialog;
            e.Handled = true;
        }
        #endregion

        protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            if (e.NewFocus == this)
            {
                _ = MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
                e.Handled = true;
            }
            base.OnGotKeyboardFocus(e);
        }

        protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            if (!IsOpen)
            {
                base.OnLostKeyboardFocus(e);
                return;
            }

            DialogManager dialogManager = ParentDialogManager;
            if ((dialogManager != null) && (dialogManager.ActiveDialog != this))
            {
                base.OnLostKeyboardFocus(e);
                return;
            }

            if (e.NewFocus is DependencyObject newFocus)
            {
                if (newFocus == this ||
                    newFocus.IsVisualDescendantOf(this) ||
                    newFocus.IsLogicalDescendantOf(this))
                {
                    base.OnLostKeyboardFocus(e);
                    return;
                }

                /*
                 * The only time we show more than one dialog at a time is if a modal
                 * dialog is presented over a non-modal dialog.  If focus was transferred
                 * into a modal dialog, then that's fine.
                 */
                Dialog parentDialog = newFocus.FindVisualAncestorByType<Dialog>();
                if (parentDialog != null &&
                    parentDialog.IsActive &&
                    parentDialog.IsModal)
                {
                    base.OnLostKeyboardFocus(e);
                    return;
                }

                ContextMenu contextMenu = newFocus.FindLogicalAncestorByType<ContextMenu>();
                if (contextMenu != null &&
                    contextMenu.PlacementTarget != null &&
                    (contextMenu.PlacementTarget.IsVisualDescendantOf(this) ||
                     contextMenu.PlacementTarget.IsLogicalDescendantOf(this)))
                {
                    base.OnLostKeyboardFocus(e);
                    return;
                }
            }

            e.Handled = true;

            if ((e.OldFocus is UIElement oldFocus) && oldFocus.IsVisualDescendantOf(this) && oldFocus.IsVisible)
            {
                _ = Keyboard.Focus(e.OldFocus);
            }
            else
            {
                _ = Keyboard.Focus(this);

                if (this.FindFirstFocusableDescendant(false) is IInputElement firstFocusableDescendant)
                {
                    _ = Keyboard.Focus(firstFocusableDescendant);
                }
            }
        }

        #region Header (Dependency Property)
        public static readonly DependencyProperty HeaderProperty =
            DependencyProperty.Register(
                "Header",
                typeof(string),
                typeof(Dialog),
                new FrameworkPropertyMetadata(string.Empty));

        public string Header
        {
            get => (string)GetValue(HeaderProperty);
            set => SetValue(HeaderProperty, value);
        }
        #endregion

        #region SubHeader (Dependency Property)
        public static readonly DependencyProperty SubHeaderProperty =
            DependencyProperty.Register(
                "SubHeader",
                typeof(string),
                typeof(Dialog),
                new FrameworkPropertyMetadata(string.Empty));

        public string SubHeader
        {
            get => (string)GetValue(SubHeaderProperty);
            set => SetValue(SubHeaderProperty, value);
        }
        #endregion

        #region ShowActivated (Dependency Property)
        public static readonly DependencyProperty ShowActivatedProperty =
            DependencyProperty.Register(
                "ShowActivated",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(true));

        public bool ShowActivated
        {
            get => (bool)GetValue(ShowActivatedProperty);
            set => SetValue(ShowActivatedProperty, value);
        }

        public void Activate()
        {
            if (!IsOpen)
            {
                throw new InvalidOperationException("Cannot activate a dialog that has not been shown.");
            }

            ActivateInternal();
        }

        private void ActivateInternal()
        {
            if (IsActive)
            {
                return;
            }

            DialogRegion.Activate(this);
        }

        public void Show()
        {
            if (_showingAsDialog)
            {
                throw new InvalidOperationException("Cannot call Show() on a dialog that was opened with ShowDialog().");
            }

            if (IsOpen)
            {
                if (ShowActivated)
                {
                    ActivateInternal();
                }

                return;
            }
            ShowInternal();
        }

        private void OnDialogCancelCommand()
        {
            if (_showingAsDialog)
            {
                DialogResult = false;
            }
            else
            {
                Close();
            }
        }

        protected DialogManager ParentDialogManager => ItemsControl.ItemsControlFromItemContainer(this) as DialogManager;

        internal bool SetFocus()
        {
            if (_settingFocus)
            {
                return false;
            }

            if (!IsModal && _rootRegionManager.Regions[ClientRegions.ModalDialogs].ActiveViews.Any())
            {
                return false;
            }

            Dialog focusedElement = Keyboard.FocusedElement as Dialog;
            bool setFocusOnContent = (focusedElement == this) || (focusedElement == null) ||
                                    (focusedElement.ParentDialogManager != ParentDialogManager);

            _settingFocus = true;
            _setFocusOnContent = setFocusOnContent;

            try
            {
                _ = Keyboard.Focus(this);
                return Focus() || setFocusOnContent;
            }
            finally
            {
                _settingFocus = false;
                _setFocusOnContent = false;
            }
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            if (((e.Source == this) || !IsActive) && SetFocus())
            {
                e.Handled = true;
            }
            base.OnMouseLeftButtonDown(e);
        }

        protected override void OnPreviewGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
        {
            base.OnPreviewGotKeyboardFocus(e);

            if (_isFocusActivating)
            {
                return;
            }

            if (e.Handled || (e.NewFocus != this) || IsActive || (ParentDialogManager == null))
            {
                return;
            }

            _isFocusActivating = true;

            try
            {
                ActivateInternal();

                if (e.OldFocus != Keyboard.FocusedElement)
                {
                    e.Handled = true;
                }
                else if (_setFocusOnContent)
                {
                    ContentPresenter activeDialogPresenter = ParentDialogManager.ActiveDialogPresenter;
                    if (activeDialogPresenter != null)
                    {
                        ParentDialogManager.UpdateLayout();
                        if (activeDialogPresenter.MoveFocus(new TraversalRequest(FocusNavigationDirection.First)))
                        {
                            e.Handled = true;
                        }
                    }
                }
            }
            finally
            {
                _isFocusActivating = false;
            }
        }

        public bool? ShowDialog()
        {
            if (_showingAsDialog)
            {
                Close();
                string _text = "Step_9355:; "
                    + "Cannot call ShowDialog() on a dialog that was already opened with ShowDialog()."
                    ;
                Console.WriteLine(_text);
                //GameLog.Client.General.Error(_text);
            }

            if (IsOpen)
            {
                string _text = "Step_9357:; "
                        + "Cannot call ShowDialog() on a dialog that is already open."
                        ;
                Console.WriteLine(_text);
                //GameLog.Client.General.Error(_text);

            }

            _showingAsDialog = true;

            try
            {
                ShowInternal();
                ActivateInternal();
                DoShowDialog();
            }
            catch
            {
                _showingAsDialog = false;

                //throw; if you want the game to crash
            }
            finally
            {
                if (Mouse.Captured == this)
                {
                    _ = Mouse.Capture(null);
                }

                _showingAsDialog = false;
                //_showingAsDialog = true; // 2025-04-19
            }

            return _dialogResult;
        }

        private void DoShowDialog()
        {
            if (!_showingAsDialog)
            {
                return;
            }

            try
            {
                _dispatcherFrame = new DispatcherFrame();
                Dispatcher.PushFrame(_dispatcherFrame);
                Close(); // 2025-04-19
            }
            catch (Exception e)
            {
                string _text = "Step_9359:; "
                        + "Cannot call ShowDialog() on a dialog that is already open." + e
                        ;
                Console.WriteLine(_text);
                GameLog.Client.General.Error(e);
            }
        }

        private void ShowInternal()
        {
            string regionName = IsModal ? ClientRegions.ModalDialogs : ClientRegions.ModelessDialogs;
            IRegion dialogRegion = _rootRegionManager.Regions[regionName];
            IRegionManager regionManager = dialogRegion.Add(this, null, true);

            DialogRegion = dialogRegion;
            DialogRegionManager = regionManager;

            _dialogResult = null;

            CollectionChangedEventManager.AddListener(
                DialogRegion.ActiveViews,
                this);

            IsOpen = true;

            if (_showingAsDialog)
            {
                return;
            }

            if (ShowActivated)
            {
                ActivateInternal();
            }
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            CloseInternal(true);
        }

        private void CloseInternal(bool raiseCloseEvents)
        {
            if (!IsOpen || _isClosing)
            {
                return;
            }

            _isClosing = true;

            if (raiseCloseEvents && !OnClosing())
            {
                _isClosing = false;
                return;
            }

            try
            {
                if (_showingAsDialog)
                {
                    DoHideDialog();
                }
            }
            catch (Exception e)
            {
                GameLog.Client.General.Error(e);
            }

            IsActive = false;
            IsOpen = false;

            try
            {
                DialogRegion.Remove(this);
            }
            catch (Exception e)
            {
                GameLog.Client.General.Error(e);
            }

            CollectionChangedEventManager.RemoveListener(
                DialogRegion.ActiveViews,
                this);

            DialogRegion = null;
            DialogRegionManager = null;

            _isClosing = false;

            if (raiseCloseEvents)
            {
                OnClosed();
            }
        }

        public event CancelRoutedEventHandler Closing
        {
            add { AddHandler(ClosingEvent, value); }
            remove { RemoveHandler(ClosingEvent, value); }
        }

        public event RoutedEventHandler Closed
        {
            add { AddHandler(ClosedEvent, value); }
            remove { RemoveHandler(ClosedEvent, value); }
        }

        protected void OnClosed()
        {
            RaiseEvent(new RoutedEventArgs(ClosedEvent, this));
        }

        protected bool OnClosing()
        {
            CancelRoutedEventArgs cancelArgs = new CancelRoutedEventArgs(ClosingEvent, this);
            RaiseEvent(cancelArgs);
            return !cancelArgs.Cancel;
        }

        private void DoHideDialog()
        {

            if (_dispatcherFrame != null)
            {
                _dispatcherFrame.Continue = false;
                _dispatcherFrame = null;
            }

            if (!_dialogResult.HasValue)
            {
                _dialogResult = false;
            }

            _showingAsDialog = false;
        }
        #endregion

        #region IsModal (Dependency Property)
        public static readonly DependencyProperty IsModalProperty =
            DependencyProperty.Register(
                "IsModal",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(false));

        public bool IsModal
        {
            get => (bool)GetValue(IsModalProperty);
            set => SetValue(IsModalProperty, value);
        }
        #endregion

        #region IsOpen (Dependency Property)
        protected static readonly DependencyPropertyKey IsOpenPropertyKey =
            DependencyProperty.RegisterReadOnly(
                "IsOpen",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(false));

        public static readonly DependencyProperty IsOpenProperty = IsOpenPropertyKey.DependencyProperty;

        public bool IsOpen
        {
            get => (bool)GetValue(IsOpenProperty);
            protected set => SetValue(IsOpenPropertyKey, value);
        }
        #endregion

        #region IsActive (Dependency Property)
        protected static readonly DependencyPropertyKey IsActivePropertyKey =
            DependencyProperty.RegisterReadOnly(
                "IsActive",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(
                    false,
                    OnIsActiveChanged));

        private static void OnIsActiveChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (!(d is Dialog dialog))
            {
                return;
            }

            if ((bool)e.NewValue)
            {
                dialog.RaiseEvent(new RoutedEventArgs(ActivatedEvent, dialog));
            }
            else
            {
                dialog.RaiseEvent(new RoutedEventArgs(DeactivatedEvent, dialog));
            }
        }

        public static readonly DependencyProperty IsActiveProperty = IsActivePropertyKey.DependencyProperty;

        public bool IsActive
        {
            get => (bool)GetValue(IsActiveProperty);
            protected internal set => SetValue(IsActivePropertyKey, value);
        }
        #endregion

        #region HasBorder (Dependency Property)
        public static readonly DependencyProperty HasBorderProperty =
            DependencyProperty.Register(
                "HasBorder",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(true));

        public bool HasBorder
        {
            get => (bool)GetValue(HasBorderProperty);
            set => SetValue(HasBorderProperty, value);
        }
        #endregion

        #region AllowCancel (Dependency Property)
        public static readonly DependencyProperty AllowCancelProperty =
            DependencyProperty.Register(
                "AllowCancel",
                typeof(bool),
                typeof(Dialog),
                new FrameworkPropertyMetadata(true));

        public bool AllowCancel
        {
            get => (bool)GetValue(AllowCancelProperty);
            set => SetValue(AllowCancelProperty, value);
        }
        #endregion

        #region DialogResult (Property)
        public bool? DialogResult
        {
            get => _dialogResult;
            set
            {
                if (!_showingAsDialog)
                {
                    Console.WriteLine("Step_7767:; ### DialogResult can only be set when the dialog is shown with ShowDialog().");
                    //throw new InvalidOperationException("DialogResult can only be set when the dialog is shown with ShowDialog().");
                    return;
                }

                if (_dialogResult == value)
                {
                    return;
                }

                _dialogResult = value;
                if (!_isClosing)
                {
                    Close();
                }
            }
        }
        #endregion

        #region IWeakEventListener Implementation
        public bool ReceiveWeakEvent(Type managerType, object sender, EventArgs e)
        {
            if (!IsOpen)
            {
                return true;
            }

            IRegion dialogRegion = DialogRegion;
            if (dialogRegion == null)
            {
                return true;
            }

            IsActive = dialogRegion.ActiveViews.Contains(this);
            return true;
        }
        #endregion
    }
}