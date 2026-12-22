package main

import (
	"fmt"
	"math"
	"os"
	"strconv"
	"syscall"
	"unsafe"
)

func run(k, n int) float64 {
	if k == 0 {
		c := 0
		for i := 2; i <= n; i++ {
			d := 2
			for d*d <= i && i%d != 0 {
				d++
			}
			if d*d > i {
				c++
			}
		}
		return float64(c)
	}
	s := 0.0
	if k == 1 {
		for i := 1; i <= n; i++ {
			s += math.Sqrt(float64(i))
		}
		return s
	}
	a := make([]float64, n)
	for i := range a {
		a[i] = float64(i + 1)
	}
	for _, x := range a {
		s += x
	}
	return s
}

var dll = syscall.NewLazyDLL("kernel32.dll")
var counter = dll.NewProc("QueryPerformanceCounter")

func read(p *syscall.LazyProc) int64 { var t int64; p.Call(uintptr(unsafe.Pointer(&t))); return t }
func main() {
	freq := float64(read(dll.NewProc("QueryPerformanceFrequency")))
	k, _ := strconv.Atoi(os.Args[1])
	n, _ := strconv.Atoi(os.Args[2])
	m, _ := strconv.Atoi(os.Args[3])
	for j := 0; j < m; j++ {
		t := read(counter)
		r := run(k, n)
		fmt.Println(float64(read(counter)-t)*1000/freq, r)
	}
}
