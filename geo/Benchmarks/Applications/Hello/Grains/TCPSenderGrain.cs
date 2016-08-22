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

namespace Hello.Grains
{
    /// <summary>
    /// Grain implementation class Grain1.
    /// </summary>
    [OneInstancePerCluster]
    public class TCPSenderGrain : Grain, ITCPSenderGrain
    {
        public async Task<string> SayHello(int reps)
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
                        Tuple<IPAddress, int> address = await TCPReceiverGrain.getGrainAddress();

                        if (address == null)
                            throw new Exception("no routing entry found in table");

                        IPEndPoint serverEndPoint = new IPEndPoint(address.Item1, address.Item2);

                        Trace("sending message to " + serverEndPoint);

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
                        Trace("caught exception: " + e);
                        if (retries == 0) throw e;
                    }

                    return JsonConvert.SerializeObject(rtts);
               }

               return "gave up after retrying a few times";
            }

        }

        private void Trace(string s)
        {
            System.Diagnostics.Trace.WriteLine("TCPSenderGrain: " + s);
        }
       

    }
}
