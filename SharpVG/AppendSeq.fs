namespace SharpVG

open System.Collections
open System.Collections.Generic

type internal AppendNode<'T> =
    | Single of 'T
    | Many of 'T array
    | Snoc of prev: AppendNode<'T> * last: 'T
    | Cons of head: 'T * next: AppendNode<'T>
    | Concat of left: AppendNode<'T> * right: AppendNode<'T>

/// Immutable, append/prepend-friendly sequence implementing seq<'T> (IEnumerable<'T>).
/// Appending or prepending a single element is O(1) without deep Seq.append iterator chains.
/// Flattening is iterative (never stack-overflows) and cached for O(1) re-enumeration.
type internal AppendSeq<'T>(node: AppendNode<'T>, count: int) =
    let mutable cached : 'T array option = None

    let materialize () =
        match cached with
        | Some arr -> arr
        | None ->
            let result = Array.zeroCreate<'T> count
            let mutable writePos = count - 1
            let mutable current = Some node
            let mutable stack : AppendNode<'T> list = []
            while current.IsSome do
                match current.Value with
                | Snoc (prev, last) ->
                    result.[writePos] <- last
                    writePos <- writePos - 1
                    current <- Some prev
                | Single item ->
                    result.[writePos] <- item
                    writePos <- writePos - 1
                    match stack with
                    | top :: rest ->
                        stack <- rest
                        current <- Some top
                    | [] ->
                        current <- None
                | Many items ->
                    let startPos = writePos - items.Length + 1
                    for i = 0 to items.Length - 1 do
                        result.[startPos + i] <- items.[i]
                    writePos <- startPos - 1
                    match stack with
                    | top :: rest ->
                        stack <- rest
                        current <- Some top
                    | [] ->
                        current <- None
                | Concat (left, right) ->
                    stack <- left :: stack
                    current <- Some right
                | Cons (head, next) ->
                    stack <- Single head :: stack
                    current <- Some next
            cached <- Some result
            result

    member internal _.Node = node
    member internal _.Count = count

    interface IEnumerable<'T> with
        member _.GetEnumerator() =
            (materialize () :> IEnumerable<'T>).GetEnumerator()

    interface IEnumerable with
        member _.GetEnumerator() =
            (materialize () :> IEnumerable).GetEnumerator()

module internal AppendSeq =

    let empty<'T> : seq<'T> = Array.empty<'T> :> seq<'T>

    let singleton (item: 'T) : seq<'T> =
        AppendSeq<'T>(Single item, 1) :> seq<'T>

    let private toArray (source: seq<'T>) : 'T array =
#if FABLE_COMPILER
        Seq.toArray source
#else
        match source with
        | :? ('T array) as arr -> arr
        | _ -> Seq.toArray source
#endif

    let appendOne (item: 'T) (source: seq<'T>) : seq<'T> =
        match source with
        | :? AppendSeq<'T> as existing ->
            AppendSeq<'T>(Snoc(existing.Node, item), existing.Count + 1) :> seq<'T>
        | _ ->
            let arr = toArray source
            if arr.Length = 0 then
                AppendSeq<'T>(Single item, 1) :> seq<'T>
            else
                AppendSeq<'T>(Snoc(Many arr, item), arr.Length + 1) :> seq<'T>

    let prependOne (item: 'T) (source: seq<'T>) : seq<'T> =
        match source with
        | :? AppendSeq<'T> as existing ->
            AppendSeq<'T>(Cons(item, existing.Node), existing.Count + 1) :> seq<'T>
        | _ ->
            let arr = toArray source
            if arr.Length = 0 then
                AppendSeq<'T>(Single item, 1) :> seq<'T>
            else
                AppendSeq<'T>(Cons(item, Many arr), arr.Length + 1) :> seq<'T>

    let appendMany (items: seq<'T>) (source: seq<'T>) : seq<'T> =
        let rightArr = toArray items
        if rightArr.Length = 0 then
            source
        else
            match source with
            | :? AppendSeq<'T> as existing ->
                AppendSeq<'T>(Concat(existing.Node, Many rightArr), existing.Count + rightArr.Length) :> seq<'T>
            | _ ->
                let leftArr = toArray source
                if leftArr.Length = 0 then
                    rightArr :> seq<'T>
                else
                    AppendSeq<'T>(Concat(Many leftArr, Many rightArr), leftArr.Length + rightArr.Length) :> seq<'T>
