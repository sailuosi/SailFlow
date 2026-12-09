using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Threading;
using System.Threading.Tasks;

namespace sailflow.AI.Agent
{
    /// <summary>
    /// Agent 节点抽象基类。子类声明工具、系统提示与输入/输出变量键。
    /// ReAct 循环（推理 → 行动 → 观察）在此完整实现。
    /// </summary>
    public abstract class AgentNodeBase
    {
        /// <summary>ReAct 最大轮次，防止死循环。</summary>
        protected virtual int MaxIterations => 10;

        /// <summary>读取用户输入的流程变量键。</summary>
        protected abstract string InputVariableKey { get; }

        /// <summary>写入最终回答的流程变量键。</summary>
        protected abstract string OutputVariableKey { get; }

        /// <summary>定义 Agent 角色与行为的系统提示。</summary>
        protected abstract string SystemPrompt { get; }

        /// <summary>本 Agent 可用的工具列表。</summary>
        protected abstract IReadOnlyList<IAgentTool> Tools { get; }

        /// <summary>
        /// 由 <see cref="AgentMultiTurnService"/> 调用的入口。
        /// 运行 ReAct 循环并返回最终文本。
        /// </summary>
        public async Task<string> ExecuteReActAsync(
            IAgentContext    ctx,
            ILlmClient       llmClient,
            CancellationToken ct = default)
        {
            var userInput = ctx.GetVariable<string>(InputVariableKey);
            if (string.IsNullOrWhiteSpace(userInput))
                userInput = ctx.GetVariable<string>("user_message") ?? string.Empty;

            Console.WriteLine($"[Agent] {GetType().Name} starting. Input key='{InputVariableKey}', length={userInput?.Length ?? 0}");

            ctx.AppendMessage(new AgentMessage("user", userInput ?? string.Empty));

            var result = await RunReActLoopAsync(ctx, llmClient, ct);
            ctx.SetVariable(OutputVariableKey, result);

            Console.WriteLine($"[Agent] {GetType().Name} finished. Output key='{OutputVariableKey}', length={result?.Length ?? 0}");
            return result ?? string.Empty;
        }

        // ─── ReAct loop ──────────────────────────────────────────

        private async Task<string> RunReActLoopAsync(
            IAgentContext     ctx,
            ILlmClient        llmClient,
            CancellationToken ct)
        {
            for (int i = 0; i < MaxIterations; i++)
            {
                Console.WriteLine($"[Agent] ReAct iteration {i + 1}/{MaxIterations}");

                var response = await llmClient.CompleteWithToolsAsync(
                    ctx.History, Tools, SystemPrompt, ct);

                if (!response.IsToolCall || response.ToolCalls.Count == 0)
                {
                    // Final answer
                    var finalText = response.TextContent ?? string.Empty;
                    ctx.AppendMessage(new AgentMessage("assistant", finalText));
                    Console.WriteLine($"[Agent] Final answer produced ({finalText.Length} chars)");
                    return finalText;
                }

                if (response.ToolCalls.Count == 1)
                {
                    // Single tool call — existing behavior
                    var toolCall = response.ToolCalls[0];
                    Console.WriteLine($"[Agent] Calling tool '{toolCall.ToolName}' | args={toolCall.Args?.ToJsonString()}");

                    ctx.AppendMessage(new AgentMessage(
                        "assistant",
                        $"[Tool call: {toolCall.ToolName}]",
                        toolCall.Id,
                        toolCall.ToolName));

                    var toolResult = await InvokeToolAsync(toolCall, ct);

                    ctx.AppendMessage(new AgentMessage(
                        "tool",
                        toolResult.Content,
                        toolCall.Id,
                        toolCall.ToolName));

                    var preview = toolResult.Content.Length > 200
                        ? toolResult.Content.Substring(0, 200) + "..."
                        : toolResult.Content;
                    Console.WriteLine($"[Agent] Tool '{toolCall.ToolName}' result: {preview}");
                }
                else
                {
                    // Parallel tool calls — one assistant message, then one tool message per call
                    Console.WriteLine($"[Agent] Parallel tool calls ({response.ToolCalls.Count}): " +
                        string.Join(", ", response.ToolCalls.Select(t => t.ToolName)));

                    ctx.AppendMessage(new AgentMessage("assistant", response.ToolCalls));

                    foreach (var toolCall in response.ToolCalls)
                    {
                        Console.WriteLine($"[Agent] Calling tool '{toolCall.ToolName}' | args={toolCall.Args?.ToJsonString()}");
                        var toolResult = await InvokeToolAsync(toolCall, ct);
                        ctx.AppendMessage(new AgentMessage(
                            "tool",
                            toolResult.Content,
                            toolCall.Id,
                            toolCall.ToolName));
                        var preview = toolResult.Content.Length > 200
                            ? toolResult.Content.Substring(0, 200) + "..."
                            : toolResult.Content;
                        Console.WriteLine($"[Agent] Tool '{toolCall.ToolName}' result: {preview}");
                    }
                }
            }

            Console.WriteLine($"[Agent] Reached max iterations ({MaxIterations}), returning fallback.");
            return "Agent reached maximum iterations without producing a final answer.";
        }

        // ─── Tool dispatch ────────────────────────────────────────

        private async Task<AgentToolResult> InvokeToolAsync(
            ToolCallRequest   req,
            CancellationToken ct)
        {
            var tool = Tools?.FirstOrDefault(t =>
                string.Equals(t.Name, req.ToolName, StringComparison.OrdinalIgnoreCase));

            if (tool == null)
            {
                var errMsg = $"Tool '{req.ToolName}' not registered for this agent.";
                Console.WriteLine($"[Agent] ERROR: {errMsg}");
                return new AgentToolResult(false, string.Empty, errMsg);
            }

            try
            {
                return await tool.ExecuteAsync(req.Args, ct);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Agent] Tool '{req.ToolName}' threw exception: {ex.Message}");
                return new AgentToolResult(false, string.Empty, ex.Message);
            }
        }
    }
}
