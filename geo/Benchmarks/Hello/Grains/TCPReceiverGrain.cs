using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System;
using Microsoft.WindowsAzure.Storage.Table;
using Orleans.MultiCluster;
using Orleans.Runtime;

namespace Hello.Grains
{

    [OneInstancePerCluster]
    public class TCPReceiverGrain : Grain, ITCPReceiverGrain
    {
        public Task<string> Init(int port)
        {
            if (tcpListener == null)
            {
                IPHostEntry host;
                IPAddress localIp = null;
                host = Dns.GetHostEntry(Dns.GetHostName());
                foreach (IPAddress ip in host.AddressList)
                {
                    if (ip.AddressFamily.ToString() == "InterNetwork")
                    {
                        localIp = ip;
                        GetLogger().Info("IP is {0}", localIp);
                        break;
                    }
                }

                tcpListener = new TcpListener(localIp, port);
                tcpListener.Start();

                return Task.FromResult(localIp.ToString());  
            }
            else
            {
                throw new OrleansException("listener already running");
            }
        }

        public async Task<string> Listen()
        {
            try
            {
                using (TcpClient tcpClient = tcpListener.AcceptTcpClient())
                {
                    string receivedmessage;
                    NetworkStream clientStream = tcpClient.GetStream();
                    int count = 0;

                    while (true)
                    {
                        // receive message
                        byte[] message = new byte[4096];
                        int bytesRead;
                        bytesRead = await clientStream.ReadAsync(message, 0, 4096);

                        // echo
                        await clientStream.WriteAsync(message, 0, bytesRead);
                        clientStream.Flush();


                        //decode received msg
                        ASCIIEncoding encoder = new ASCIIEncoding();

                        receivedmessage = encoder.GetString(message, 0, bytesRead);
                        GetLogger().Info("echoed message {0} ", message);

                        if (receivedmessage == "done")
                            break;

                        count++;
                    };

                    return count.ToString();
                }
            }
            finally
            {
                tcpListener.Stop();
                tcpListener = null;
            }
        }

        private TcpListener tcpListener;
    }
}
