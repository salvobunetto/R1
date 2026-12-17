using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace R1KeyboardEmulator.Services
{
    public class R1DeviceMonitor : IDisposable
    {
        private readonly R1Device _device;
        private CancellationTokenSource? _cts;
        private Task? _task;

        public int CheckIntervalMs { get; set; } = 2000;

        public R1DeviceMonitor(R1Device device)
        {
            _device = device;
        }

        public void Start()
        {
            if (_task != null)
                return;

            _cts = new CancellationTokenSource();
            var token = _cts.Token;

            _task = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        if (_device.IsConnected)
                        {
                            if (!IsDeviceAlive())
                            {
                                Debug.WriteLine("R1 scollegato.");
                                _device.Disconnect();
                            }
                        }
                        else
                        {
                            TryReconnect();
                        }
                    }
                    catch (Exception ex)
                    {
                        Debug.WriteLine("Monitor error: " + ex.Message);
                    }

                    await Task.Delay(CheckIntervalMs, token);
                }
            }, token);
        }

        private bool IsDeviceAlive()
        {
            try
            {
                return _device.Ping();
            }
            catch
            {
                return false;
            }
        }

        private void TryReconnect()
        {
            Debug.WriteLine("Tentativo reconnect R1...");

            try
            {
                if (_device.Connect())
                {
                    _device.StartEnabledModules();

                    Debug.WriteLine("R1 riconnesso.");
                }
            }
            catch (Exception ex)
            {
                Debug.WriteLine("R1 reconnect error: " + ex.Message);
            }
        }

        public void Stop()
        {
            try
            {
                _cts?.Cancel();
                _task?.Wait(500);
            }
            catch { }

            _cts = null;
            _task = null;
        }

        public void Dispose() => Stop();
    }
}
