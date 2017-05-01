using Orleans;
using Hello.Interfaces;
using System.Threading.Tasks;
using GeoBenchmarks.Common;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System;
using Microsoft.WindowsAzure.Storage.Table;
using System.Diagnostics;
using System.Collections.Generic;
using Newtonsoft.Json;
using Orleans.MultiCluster;
using Orleans.Runtime;

namespace Hello.Grains
{
    /// <summary>
    /// Grain implementation class Grain1.
    /// </summary>
    [OneInstancePerCluster]
    public class TCPSenderGrain : Grain, ITCPSenderGrain
    {
        public async Task<string> SayHello(string addressString, int port, int reps)
        {
            using (TcpClient client = new TcpClient())
            {

                int retries = 100;
                List<int> rtts = null;
                while (retries-- > 0)
                {
                    var sw = new Stopwatch();
                    try
                    {
                        IPAddress address = IPAddress.Parse(addressString);
                        IPEndPoint serverEndPoint = new IPEndPoint(address, port);

                        GetLogger().Info("sending message to " + serverEndPoint);

                        client.Connect(serverEndPoint);

                        NetworkStream clientStream = client.GetStream();

                        ASCIIEncoding encoder = new ASCIIEncoding();
                        byte[] himessage = encoder.GetBytes("hi");
                        byte[] donemessage = encoder.GetBytes("done");
                        byte[] receivebuffer = new byte[4096];

                        rtts = new List<int>();

                        for (int i = 0; i < reps; i++)
                        {
                            sw.Start();

                            // send message
                            await clientStream.WriteAsync(himessage, 0, himessage.Length);
                            clientStream.Flush();

                            // receive echo
                            int bytesRead;
                            bytesRead = await clientStream.ReadAsync(receivebuffer, 0, 4096);
                            
                            sw.Stop();
                            rtts.Add((int) sw.ElapsedTicks / 10);
                            sw.Reset();

                            await Task.Delay(50);
                        }


                        // send final message
                        await clientStream.WriteAsync(donemessage, 0, donemessage.Length);
                        clientStream.Flush();

                      

                        retries = 0;
                    }
                    catch (Exception e)
                    {
                        GetLogger().Info("caught exception: " + e);
                        if (retries == 0) throw e;
                    }

                    return JsonConvert.SerializeObject(rtts);
               }

               throw new OrleansException("gave up after retrying a few times");
            }

        }
 

    }
}
