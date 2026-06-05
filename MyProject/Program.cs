using System;
using System.Net.Http;

using HttpClient client = new HttpClient(); 

string url = "http://localhost:5016/api/Users";

string response = await client.GetStringAsync(url);

Console.WriteLine(response);