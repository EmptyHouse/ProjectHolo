using UnityEngine;
using System;


namespace EmptyHouseGames.ProjectHolo
{
    [System.Serializable]
    public struct FVector2
    {
        public float X, Y;

        public FVector2 Normalized => this / Magnitude;
        public FVector2 SafeNormalized => (X == 0f && Y == 0f) ? FVector2.Zero : Normalized; 
        // For strictly comparison reasons. This will not be good for any kind of geometry math we may need
        public float SqrMagnitude => X * X + Y * Y;
        // Returns the magnitude of the Vector. Keep in mind this is an expensive calculation so use it sparingly if possible
        public float Magnitude => Mathf.Sqrt(X * X + Y * Y);

        public FVector2(float X, float Y = 0)
        {
            this.X = X;
            this.Y = Y;
        }

        public static readonly FVector2 Up = new FVector2(0, 1);
        public static readonly FVector2 Down = new FVector2(0, -1);
        public static readonly FVector2 Right = new FVector2(1, 0);
        public static readonly FVector2 Left = new FVector2(-1, 0);

        public static readonly FVector2 One = new FVector2(1, 1);
        public static readonly FVector2 Zero = new FVector2(0, 0);

        public static implicit operator Vector2(FVector2 ehVec)
            => new Vector2(ehVec.X, ehVec.Y);
        public static implicit operator FVector2(Vector2 v)
            => new FVector2(v.x, v.y);
        public static implicit operator FVector2(Vector3 v)
            => new FVector2(v.x, v.y);
        public static implicit operator Vector3(FVector2 v)
            => new Vector3(v.X, v.Y, 0);
        public static FVector2 operator +(FVector2 a, FVector2 b)
            => new FVector2(a.X + b.X, a.Y + b.Y);
        public static FVector2 operator -(FVector2 a, FVector2 b)
            => new FVector2(a.X - b.X, a.Y - b.Y);
        public static FVector2 operator *(FVector2 a, FVector2 b)
            => new FVector2(a.X * b.X, a.Y * b.Y);
        public static FVector2 operator *(float m, FVector2 a)
            => new FVector2(a.X * m, a.Y * m);
        public static FVector2 operator *(FVector2 a, float m)
            => new FVector2(a.X * m, a.Y * m);
        public static FVector2 operator /(FVector2 a, float m)
            => new FVector2(a.X / m, a.Y / m);
        public static bool operator ==(FVector2 a, FVector2 b)
            => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(FVector2 a, FVector2 b)
            => a.X != b.X || a.Y != b.Y;
        public static FVector2 Lerp(FVector2 a, FVector2 b, float t)
            => a + (b - a) * t;

        public static FVector2 FromRadians(float r)
            => new FVector2(Mathf.Cos(r), Mathf.Sin(r));

        public override bool Equals(object obj)
        {
            if (obj is FVector2 vec) return this == vec;
            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public void Normalize()
        {
            FVector2 NormalizedVector = Normalized;
            X = NormalizedVector.X;
            Y = NormalizedVector.Y;
        }

        public override string ToString()
        {
            return "[X: " + X + ", Y: " + Y + "]";
        }
    }

    [System.Serializable]
    public struct FVector3
    {
        public float X, Y, Z;
        
        public static implicit operator Vector3(FVector3 v)
            => new Vector3(v.X, v.Y, v.Z);

        public override string ToString()
        {
            return string.Format("[X: {0} Y: {1} Z: {2}]", X.ToString(), Y.ToString(), Z.ToString());
        }
    }

    [System.Serializable]
    public struct FVector2Int
    {
        public int X, Y;

        public FVector2Int(int X) : this(X, 0) { }

        public FVector2Int(int X, int Y)
        {
            this.X = X;
            this.Y = Y;
        }

        public static readonly FVector2Int Up = new FVector2Int(0, 1);
        public static readonly FVector2Int Down = new FVector2Int(0, -1);
        public static readonly FVector2Int Left = new FVector2Int(-1, 0);
        public static readonly FVector2Int Right = new FVector2Int(1, 0);

        public static readonly FVector2Int One = new FVector2Int(1, 1);
        public static readonly FVector2Int Zero = new FVector2Int(0, 0);

        public static implicit operator Vector2Int(FVector2Int vec)
            => new Vector2Int(vec.X, vec.Y);
        public static implicit operator FVector2Int(Vector2Int vec)
            => new FVector2Int(vec.x, vec.y);

        public static FVector2Int operator +(FVector2Int a, FVector2Int b)
            => new FVector2Int(a.X + b.X, a.Y + b.Y);
        public static FVector2Int operator -(FVector2Int a, FVector2Int b)
            => new FVector2Int(a.X - b.X, a.Y - b.Y);
        public static FVector2Int operator *(FVector2Int a, FVector2Int b)
            => new FVector2Int(a.X * b.X, a.Y * b.Y);
        public static FVector2Int operator /(FVector2Int a, FVector2Int b)
            => new FVector2Int(a.X / b.X, a.Y / b.Y);
        public static FVector2Int operator *(int m, FVector2Int a)
            => new FVector2Int(m * a.X, m * a.Y);
        public static FVector2Int operator *(FVector2Int a, int m)
            => new FVector2Int(m * a.X, m * a.Y);
        public static bool operator ==(FVector2Int a, FVector2Int b)
            => a.X == b.X && a.Y == b.Y;
        public static bool operator !=(FVector2Int a, FVector2Int b)
            => a.X != b.X || a.Y != b.Y;

        public override bool Equals(object obj)
        {
            if (obj is FVector2Int vec) return this == vec;
            return false;
        }

        public override int GetHashCode()
        {
            return base.GetHashCode();
        }

        public override string ToString()
        {
            return "[X: " + X + ", Y: " + Y + "]";
        }
    }
}

namespace EmptyHouseGames.ProjectHolo.Collections
{
    // Queue that can remove elements. Only works if type is class
    public class EHQueue<T> where T : class
    {
        private Node Front;
        private Node Back;
        public int Size { get; private set; }

        public EHQueue()
        {
            Front = Back = null;
        }

        public bool RemoveElement(T data)
        {
            Node currentNode = Front;
            while (currentNode != null)
            {
                if (currentNode.data == data)
                {
                    return true;
                }
            }
            return false;
        }

        public void Enqueue(T data)
        {
            Node newNode = new Node(data);
            if (Back == null)
            {
                Front = Back = newNode;
                ++Size;
                return;
            }
            Back.next = newNode;
            Back = newNode;
            ++Size;
        }

        public T Dequeue()
        {
            if (Front == null)
            {
                throw new InvalidOperationException();
            }
            Node returnNode = Front;
            Front = Front.next;
            if (Front == null)
            {
                Back = null;
            }
            --Size;
            return returnNode.data;
        }

        public EHQueue<T> Copy()
        {
            EHQueue<T> CopiedQueue = new EHQueue<T>();
            if (Size == 0) return CopiedQueue;
            CopiedQueue.Front = new Node(Front.data);
            if (Size == 1)
            {
                CopiedQueue.Back = CopiedQueue.Front;
                return CopiedQueue;
            }
            Node OldQueueNode = Front;
            Node NewQueueNode = CopiedQueue.Front;
            while (OldQueueNode.next != null)
            {
                NewQueueNode.next = new Node(OldQueueNode.next.data);
                OldQueueNode = OldQueueNode.next;
                NewQueueNode = NewQueueNode.next;
            }

            return CopiedQueue;
        }

        internal class Node
        {
            public readonly T data;
            public Node next;
            public Node(T data)
            {
                this.data = data;
            }
        }
    }


    public class EHPriorityQueue<T> where T : IComparable
    {
        private const int DefaultInitSize = 8;
        private const int SizeMultiple = 2;

        private T[] Arr;
        // current size of the heap
        private int Size;
        // A min heap will prioritise lower values at the top of the list
        private readonly bool IsMinHeap;

        public EHPriorityQueue() : this(false, DefaultInitSize)
        {

        }

        public EHPriorityQueue(int InitSize) : this(false, InitSize)
        {

        }

        public EHPriorityQueue(bool IsMinHeap) : this(IsMinHeap, DefaultInitSize)
        {

        }

        public EHPriorityQueue(bool IsMinHeap, int InitSize)
        {
            this.IsMinHeap = IsMinHeap;
            Arr = new T[InitSize];
        }

        public bool IsEmpty()
        {
            return Size <= 0;
        }

        public void Push(T ElementToAdd)
        {
            ++Size;
            if (Size >= Arr.Length)
            {
                T[] TempArr = new T[Arr.Length * SizeMultiple];
                for (int i = 0; i < Arr.Length; ++i)
                {
                    TempArr[i] = Arr[i];
                }
                Arr = TempArr;
            }

            Arr[Size] = ElementToAdd;
            if (IsMinHeap) Min_BubbleUp(Size);
            else Max_BubbleUp(Size);
        }

        public T Pop()
        {
            if (IsEmpty())
            {
                return default(T);
            }
            T Element = Arr[1];
            Arr[1] = Arr[Size];
            Arr[Size] = default(T);

            --Size;
            if (IsMinHeap) Min_Heapify(1);
            else Max_Heapify(1);
            return Element;
        }

        public T Peek()
        {
            return IsEmpty() ? default(T) : Arr[1];
        }

        public void Clear()
        {
            for (int i = 0; i <= Size; ++i)
            {
                Arr[i] = default(T);
            }
            Size = 0;
        }

        private void Max_Heapify(int ElementIndex)
        {
            int Left = ElementIndex * 2;
            int Right = ElementIndex * 2 + 1;
            int LargestIndex = ElementIndex;

            if (Left <= Size && Arr[Left].CompareTo(Arr[LargestIndex]) > 0)
            {
                LargestIndex = Left;
            }
            if (Right <= Size && Arr[Right].CompareTo(Arr[LargestIndex]) > 0)
            {
                LargestIndex = Right;
            }

            if (LargestIndex == ElementIndex) return;
            
            Swap(ElementIndex, LargestIndex);
            Max_Heapify(LargestIndex);
        }

        private void Min_Heapify(int ElementIndex)
        {
            int Left = ElementIndex * 2;
            int Right = ElementIndex * 2 + 1;
            int LargestIndex = ElementIndex;

            if (Left <= Size && Arr[Left].CompareTo(Arr[LargestIndex]) < 0)
            {
                LargestIndex = Left;
            }
            if (Right <= Size && Arr[Right].CompareTo(Arr[LargestIndex]) < 0)
            {
                LargestIndex = Right;
            }

            if (LargestIndex == ElementIndex) return;
            
            Swap(ElementIndex, LargestIndex);
            Max_Heapify(LargestIndex);
        }

        private void Max_BubbleUp(int ElementIndex)
        {
            if (ElementIndex / 2 == 0)
            {
                return;
            }

            if (Arr[ElementIndex].CompareTo(Arr[ElementIndex / 2]) > 0)
            {
                Swap(ElementIndex, ElementIndex / 2);
                Max_BubbleUp(ElementIndex / 2);
            }
        }

        private void Min_BubbleUp(int ElementIndex)
        {
            if (ElementIndex / 2 == 0)
            {
                return;
            }

            if (Arr[ElementIndex].CompareTo(Arr[ElementIndex / 2]) >= 0) return;
            
            Swap(ElementIndex, ElementIndex / 2);
            Max_BubbleUp(ElementIndex / 2);
        }

        public T[] ToArray()
        {
            T[] array = new T[Size]; ;
            for (int i = 0; i < Size; ++i)
            {
                array[i] = Arr[i];
            }
            return array;
        }

        private void Swap(int Index1, int Index2)
        {
            T Placeholder = Arr[Index1];
            Arr[Index1] = Arr[Index2];
            Arr[Index2] = Placeholder;
        }
    }

    public class EHLinkedListNode<T>
    {
        public EHLinkedListNode<T> Prev;
        public EHLinkedListNode<T> Next;
        public T Value;

        public EHLinkedListNode(T Value)
        {
            this.Value = Value;
        }
    }

    public class EHLinkedList<T>
    {
        public EHLinkedListNode<T> Head;

        public void AddNodeFirst(T NewValue)
        {
            EHLinkedListNode<T> NewNode = new EHLinkedListNode<T>(NewValue);
            if (Head != null) Head.Prev = NewNode;
            NewNode.Next = Head;
        }

        public void RemoveNode(EHLinkedListNode<T> Node)
        {
            if (Node == null) return;
            if (Head == Node)
            {
                Head = null;
                return;
            }

            Node.Prev.Next = null;
        }

        public int Count()
        {
            int Count = 0;
            EHLinkedListNode<T> CurrentNode = Head;
            while (CurrentNode != null)
            {
                Count++;
                CurrentNode = CurrentNode.Next;
            }

            return Count;
        }

        public bool IsEmpty() => Head == null;
    }
}
