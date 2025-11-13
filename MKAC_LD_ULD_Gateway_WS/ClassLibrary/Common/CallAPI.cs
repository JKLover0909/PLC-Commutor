using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http.Headers;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;

namespace ClassLibrary.Common
{
    public static class CallAPI
    {
        public static HttpClient client;
        public static void createHttpClient(string token)
        {
            client = new HttpClient();
            client.DefaultRequestHeaders.Accept.Clear();
            client.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        public static async Task<R> getResponse<P, R>(string address, P parameter, string token)
        {
            createHttpClient(token);
            var response = Activator.CreateInstance<R>();
            try
            {
                HttpResponseMessage responsePost = await client.PostAsJsonAsync(address, parameter);
                if (responsePost.IsSuccessStatusCode)
                {
                    response = await responsePost.Content.ReadAsAsync<R>();
                }
                
                return response;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                return response;
            }
        }
    }
}
