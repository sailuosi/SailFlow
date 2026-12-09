using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using System.Net.Http;
using System.Net.Http.Headers;
using Newtonsoft.Json;

namespace sailflow.utils
{
    /// <summary>
    /// 请求体的 MIME 格式。
    /// </summary>
    public enum MimeFormat
    {
        /// <summary>XML。</summary>
        XML = 0,

        /// <summary>JSON。</summary>
        JSON = 1
    }

    /// <summary>
    /// 基于 <see cref="HttpClient"/> 的简易 HTTP 调用。
    /// </summary>
    public class HttpClientHelper
    {
        private const string WebApiRequestHeaderAuthorization = "Authorization";
        private const string WebApiRequestHeaderNamePrefix = "BASIC ";
        private const string WebApiRequestHeaderNameHashed = "BASIC-HASHED";

        private static readonly HttpClient HttpClient;

        /// <summary>
        /// 请求地址。
        /// </summary>
        private string URL
        {
            get;
            set;
        }

        static HttpClientHelper()
        {
            HttpClient = new System.Net.Http.HttpClient();
            HttpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }

        /// <summary>
        /// 按地址创建帮助实例。
        /// </summary>
        /// <param name="url">请求地址；空字符串则不绑定。</param>
        /// <returns>帮助实例。</returns>
        public static HttpClientHelper CreateHelper(string url)
        {
            var helper = new HttpClientHelper();

            if (url != string.Empty)
            {
                helper.URL = url;
            }
            return helper;
        }


        /// <summary>
        /// 以 GET 取回响应文本。
        /// </summary>
        /// <returns>响应正文。</returns>
        public string Get()
        {
            using (var response = HttpClient.GetAsync(URL).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                return message;
            }
        }

        /// <summary>
        /// 以 GET 取回并反序列化为指定类型。
        /// </summary>
        public T1 Get<T1>()
            where T1 : class
        {
            using (var response = HttpClient.GetAsync(URL).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T1>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 POST 提交并反序列化响应。
        /// </summary>
        public T2 Post<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PostAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T2>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 POST 提交并返回响应结果。
        /// </summary>
        public ResponseResult Post(dynamic t)
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PostAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<ResponseResult>(message);
                return result;
            }
        }

        /// <summary>
        /// 查询并返回实体列表。
        /// </summary>
        public List<T2> Query<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PostAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<ResponseResult<List<T2>>>(message);
                return result.Entity;
            }
        }

        /// <summary>
        /// 以 POST 插入并反序列化响应。
        /// </summary>
        public T2 Insert<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PostAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T2>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 PUT 更新并反序列化响应。
        /// </summary>
        public T2 Update<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PutAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T2>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 PUT 提交并反序列化响应。
        /// </summary>
        public T2 Put<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PutAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T2>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 PUT 提交并返回响应结果。
        /// </summary>
        public ResponseResult Put(dynamic t)
        {
            string jsonValue = JsonConvert.SerializeObject(t);
            using (StringContent content = new StringContent(jsonValue, Encoding.UTF8, "application/json"))
            using (var response = HttpClient.PutAsync(URL, content).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<ResponseResult>(message);
                return result;
            }
        }

        /// <summary>
        /// 以 DELETE 取回响应文本。
        /// </summary>
        public string Delete()
        {
            using (var response = HttpClient.DeleteAsync(URL).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                return message;
            }
        }

        /// <summary>
        /// 以 DELETE 取回并反序列化为指定类型。
        /// </summary>
        public T1 Delete<T1>()
            where T1 : class
        {
            using (var response = HttpClient.DeleteAsync(URL).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T1>(message);
                return result;
            }
        }

        /// <summary>
        /// 带请求体删除并反序列化响应。
        /// </summary>
        public T2 Delete<T1, T2>(T1 t)
            where T1 : class
            where T2 : class
        {
            // 注意：HttpClient的DeleteAsync方法不支持请求体
            // 这里使用自定义的HttpRequestMessage来实现带请求体的DELETE请求
            var request = new HttpRequestMessage(HttpMethod.Delete, URL)
            {
                Content = new StringContent(JsonConvert.SerializeObject(t), Encoding.UTF8, "application/json")
            };

            using (request)
            using (var response = HttpClient.SendAsync(request).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<T2>(message);
                return result;
            }
        }

        /// <summary>
        /// 带请求体删除并返回响应结果。
        /// </summary>
        public ResponseResult Delete(dynamic t)
        {
            var request = new HttpRequestMessage(HttpMethod.Delete, URL)
            {
                Content = new StringContent(JsonConvert.SerializeObject(t), Encoding.UTF8, "application/json")
            };

            using (request)
            using (var response = HttpClient.SendAsync(request).Result)
            {
                var message = response.Content.ReadAsStringAsync().Result;
                var result = JsonConvert.DeserializeObject<ResponseResult>(message);
                return result;
            }
        }
    }
}
