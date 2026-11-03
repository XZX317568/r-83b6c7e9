using System;
using System.Linq;

public static class InvokeFuncExtensions
{
	public static bool BoolReduceOR(bool a, bool b)
	{
		return a | b;
	}

	public static bool BoolReduceAND(bool a, bool b)
	{
		return a & b;
	}

	public static int BoolReduceMax(int a, int b)
	{
		return Math.Max(a, b);
	}

	public static int BoolReduceMin(int a, int b)
	{
		return Math.Min(a, b);
	}

	public static R InvokeAllReduce<R>(this Func<R> func, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke()).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, R>(this Func<T0, R> func, T0 p0, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, R>(this Func<T0, T1, R> func, T0 p0, T1 p1, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, R>(this Func<T0, T1, T2, R> func, T0 p0, T1 p1, T2 p2, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, T3, R>(this Func<T0, T1, T2, T3, R> func, T0 p0, T1 p1, T2 p2, T3 p3, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2, p3)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, T3, T4, R>(this Func<T0, T1, T2, T3, T4, R> func, T0 p0, T1 p1, T2 p2, T3 p3, T4 p4, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2, p3, p4)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, T3, T4, T5, R>(this Func<T0, T1, T2, T3, T4, T5, R> func, T0 p0, T1 p1, T2 p2, T3 p3, T4 p4, T5 p5, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2, p3, p4, p5)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, T3, T4, T5, T6, R>(this Func<T0, T1, T2, T3, T4, T5, T6, R> func, T0 p0, T1 p1, T2 p2, T3 p3, T4 p4, T5 p5, T6 p6, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2, p3, p4, p5, p6)).Aggregate(reduce);
	}

	public static R InvokeAllReduce<T0, T1, T2, T3, T4, T5, T6, T7, R>(this Func<T0, T1, T2, T3, T4, T5, T6, T7, R> func, T0 p0, T1 p1, T2 p2, T3 p3, T4 p4, T5 p5, T6 p6, T7 p7, Func<R, R, R> reduce)
	{
		return (from f in func.GetInvocationList()
			select (R)f.DynamicInvoke(p0, p1, p2, p3, p4, p5, p6, p7)).Aggregate(reduce);
	}
}
