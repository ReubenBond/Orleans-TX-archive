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

namespace Hello.Grains
{
    /// <summary>
    /// Grain implementation class Grain1.
    /// </summary>
    /// 
    [OneInstancePerCluster]
    public class TCPReceiverGrain : Grain, ITCPReceiverGrain
    {

      

        public override Task OnActivateAsync()
        {

            Console.WriteLine("OnActivateAsync");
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
                        Trace(string.Format("IP is {0} ", localIp));
                    }
                }

                tcpListener = new TcpListener(localIp, 15001);
                tcpListener.Start();
                register(this, 15001, "mygrain");
            }

            return base.OnActivateAsync();
        }

        public async Task<string> listenMessages()
        {
            using (TcpClient tcpClient = tcpListener.AcceptTcpClient())
            {
                string receivedmessage;
                NetworkStream clientStream = tcpClient.GetStream();
                int count = 0;

                while(true)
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
                    Trace(string.Format("echoed message {0} ", message));

                    if (receivedmessage == "done")
                        break;

                    count++;

                };

                return count.ToString();
            }
        }

        private TcpListener tcpListener;


        public override Task OnDeactivateAsync()
        {
            tcpListener.Stop();
            return base.OnDeactivateAsync();
        }

        private void Trace(string s)
        {
            System.Diagnostics.Trace.WriteLine("TCPReceiverGrain: " + s);
        }

        public static string TCP_GRAIN_TABLE = "tcphellotable";

        public static async void register(Orleans.Grain pGrain, int port, string pKey)
        {
            IPHostEntry host;
            IPAddress localIp = null;
            host = Dns.GetHostEntry(Dns.GetHostName());
            foreach (IPAddress ip in host.AddressList)
            {
                if (ip.AddressFamily.ToString() == "InterNetwork")
                {
                    localIp = ip;
                    Console.WriteLine("IP is {0} ", localIp);
                }
            }
            RoutingEntity grain = new RoutingEntity(localIp, port);
            CloudTableClient tableClient = Config.GetConductorStorage().CreateCloudTableClient();
            AzureUtils.createTable(tableClient, TCP_GRAIN_TABLE);
            await AzureUtils.updateEntity<RoutingEntity>(tableClient, TCP_GRAIN_TABLE, grain);
        }
        public static async Task<Tuple<IPAddress, int>> getGrainAddress()
        {
            IPAddress grainIP = null;
            int grainPort = 0;
            RoutingEntity registerEntity = null;

            var account = Config.GetConductorStorage();
            CloudTableClient tableClient = AzureUtils.getTableClient(account);
            CloudTable table = tableClient.GetTableReference(TCPReceiverGrain.TCP_GRAIN_TABLE);

            TableResult result = await AzureUtils.findEntity<RoutingEntity>(tableClient, TCP_GRAIN_TABLE, PKEY, RKEY);
            if (result == null)
            {
                throw new Exception("Failed to retrieve grain");
            }
            else
            {
                registerEntity = (RoutingEntity)result.Result;
                grainIP = IPAddress.Parse(registerEntity.ipAddress);
                grainPort = registerEntity.port;
            }
            return new Tuple<IPAddress, int>(grainIP, grainPort);

        }

        private static string PKEY = "0";
        private static string RKEY = "0";

        [Serializable]
        public class RoutingEntity : TableEntity
        {
            // assume no . in partition key

            public string ipAddress { get; set; }
            public int port { get; set; }

            public RoutingEntity(IPAddress pAddress, int pListeningPort)
            {
                this.ipAddress = pAddress.ToString();
                this.PartitionKey = PKEY;
                this.RowKey = RKEY;
                this.port = pListeningPort;
            }

            public RoutingEntity()
            {

            }
        }

   
    }


}
