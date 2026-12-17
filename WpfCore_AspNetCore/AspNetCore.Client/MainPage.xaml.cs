using OpenRiaServices.Client;
using OpenRiaServices.Client.Authentication;
using SimpleApplication.Web;
using SimpleApplication.Web.Model;
using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using AspNetCore.Client;
using System.Threading;
using AspNetCore;
using System.Diagnostics;
using System.Threading.Tasks;

namespace SimpleApplication.Client
{
    public partial class MainPage : Page
    {
        private SampleDomainContext _ctx = new SampleDomainContext();

        public MainPage()
        {
            InitializeComponent();

            this.entities.ItemsSource = _ctx.RangeItems;
            this._items.ItemsSource = _ctx.RangeItems;

            App.Current.DispatcherUnhandledException += Current_DispatcherUnhandledException;
            AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
            // Dispatcher.UnhandledException From a single specific UI dispatcher thread.
            // Application.Current.DispatcherUnhandledException From the main UI dispatcher thread in your WPF application.
            // TaskScheduler.UnobservedTaskException
            TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;
        }

        private void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            MessageBox.Show("CurrentDomain_UnhandledException");
        }

        private void TaskScheduler_UnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            MessageBox.Show("TaskScheduler_UnobservedTaskException");
        }

        public string Status1
        {
            get { return _staus1; }
            set
            {
                _staus1 = DateTime.Now.ToString() + ": " + value; ;
                txt.Text = (_staus1 + Environment.NewLine + _staus2);
            }
        }
        private string _staus1 = string.Empty;

        public string Status2
        {
            get { return _staus2; }
            set
            {
                _staus2 = DateTime.Now.ToString() + ": " + value;
                txt.Text = (_staus1 + Environment.NewLine + _staus2);
            }
        }

        private string _staus2 = string.Empty;

        private async void Invoke1_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Status1 = string.Format("starting Invoke 1");
                var res = await _ctx.AddOneAsync(23);
                Status1 = string.Format("AddOneTaskAsync(23) = {0}", res.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error" + ex.Message);
            }
        }

        private void Current_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            Debugger.Break();
        }

        private async void Invoke2_OnClick(object sender, RoutedEventArgs e)
        {
            try
            {
                Status2 = string.Format("starting Invoke 2");
                var res = await _ctx.AddOneAsync(22);
                Status2 = string.Format("AddOneTaskAsync(22) = {0}", res.Value);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error" + ex.Message);
            }
        }

        private void Get_Click(object sender, RoutedEventArgs e)
        {
            var query = _ctx.GetRangeQuery();
            query.IncludeTotalCount = true;
            query = (from r in query
                     where r.Id > 1
                     orderby r.Id descending
                     select r
                    ).Take(2);
            _ctx.Load(query
               , res =>
               {
                   entities.ItemsSource = res.Entities;
                   _items.ItemsSource = _ctx.RangeItems;
               }, null);
        }

        private void Async1_OnClick(object sender, RoutedEventArgs e)
        {
            _ctx.Load(_ctx.GetRangeByIdTaskQuery(1), (res) =>
            {
                if (res.HasError)
                {
                    res.MarkErrorAsHandled();
                    async1Res.Text = res.Error.ToString();
                }
                else
                    async1Res.Text = string.Format("Returned a {0}", res.Entities.FirstOrDefault());
            }, null);
        }

        private void Async2_OnClick(object sender, RoutedEventArgs e)
        {
            _ctx.Load(_ctx.GetQueryableRangeTaskQuery(), (res) =>
            {
                if (res.HasError)
                {
                    res.MarkErrorAsHandled();
                    async2Res.Text = res.Error.ToString();
                }
                else
                    async2Res.Text = string.Format("Returned a {0}", res.Entities.FirstOrDefault());
            }, null);
        }

        private void Submit_Click(object sender, RoutedEventArgs e)
        {
            _ctx.SubmitChanges(res =>
            {
                if (res.HasError)
                {
                    res.MarkErrorAsHandled();
                    submitRes.Text = res.Error.ToString();
                }
                else
                    submitRes.Text = "Submit ok";
            }, null);
        }

        private void NormalException_OnClick(object sender, RoutedEventArgs e)
        {
            _ctx.Load(_ctx.GetRangeWithNormalExceptionQuery(), res =>
            {
                UpdateResults(res, _normalExceptionRes, "Normal exception");
            }, null);
        }

        private void NotAuthorized_OnClick(object sender, RoutedEventArgs e)
        {
            _ctx.Load(_ctx.GetRangeWithNotAuthorizedQuery(), res =>
            {
                UpdateResults(res, _notAuthorizedRes, "Mot authorized");
            }, null);
        }

        private void DomainException_OnClick(object sender, RoutedEventArgs e)
        {
            _ctx.Load(_ctx.GetQueryableRangeWithExceptionFirstQuery(), res =>
            {
                UpdateResults(res, _domainExceptionRes, "Domain exception");
            }, null);
        }

        private static void UpdateResults(LoadOperation<RangeItem> res, TextBlock textBox, string operation)
        {
            if (res.HasError)
            {
                res.MarkErrorAsHandled();
                textBox.Text = string.Format("{0} had error of type {1} with message '{2}'",
                        operation,
                        res.Error.GetType(),
                        res.Error.Message);
            }
            else
                textBox.Text = string.Format("{0} loaded {1} entities successfully", operation, res.Entities.Count());
        }

        private static void UpdateResults<T>(Task<InvokeResult<T>> res, TextBlock textBox, string operation)
        {
            if (res.Exception is { } ex)
            {
                textBox.Text = string.Format("{0} had error of type {1} with message '{2}'",
                        operation,
                        ex.GetType(),
                        ex.Message);
            }
            else
                textBox.Text = string.Format("{0} invoked successfully with result {1}", operation, res.Result.Value);
        }

        private void InvokeComplex_OnClick(object sender, RoutedEventArgs e)
        {
            ComplexType2 c = new ComplexType2 { A = 23, B = "Lite text" };
            _ctx.GetRangeWithComplexParameterPOSTAsync(c, 23, "heJ")
                .ContinueWith(res =>
                {
                    UpdateResults(res, _invokeComplexRes1, "GetRangeWithComplexParameterPOST");
                }, TaskScheduler.FromCurrentSynchronizationContext());

            _ctx.GetRangeWithComplexParameterGETAsync(c, 23, "heJ")
                .ContinueWith(res =>
                {
                    UpdateResults(res, _invokeComplexRes2, "GetRangeWithComplexParameterGET");
                }, TaskScheduler.FromCurrentSynchronizationContext());
        }

        private void Login_OnClick(object sender, RoutedEventArgs e)
        {
            var loginParameters = new LoginParameters(_loginName.Text, _loginPassword.Text);

            WebContext.Current.Authentication.Login(loginParameters,
                (res) =>
                {
                    if (res.LoginSuccess)
                        _userName.Text = res.User.Identity.Name;
                    else if (!res.HasError)
                        _userName.Text = "Login failed (Wrong username password?)";
                    else
                        _userName.Text = string.Format("Login error: {0}", res.Error);
                }, null);
        }

        private void Logout_OnClick(object sender, RoutedEventArgs e)
        {
            WebContext.Current.Authentication.Logout(false);
        }
    }
}
