fn run(k:i32,n:i32)->f64{
 if k==3{let mut t=0;for i in 1..=n{if i%17<8{t+=i%97}else{t-=i%13}}return t as f64}
 if k>=4{let s=std::fs::read_to_string("fixture.txt").unwrap();return (if k==4{s.len()}else{s.find("END!").unwrap()}) as f64}
if k==0{let mut c=0;for i in 2..=n{
 let mut d=2;while d*d<=i && i%d!=0{d+=1} if d*d>i{c+=1}
 }return c as f64}
 let mut s=0.0;
 if k==1{for i in 1..=n{s+=(i as f64).sqrt()}return s}
 let mut a=Vec::with_capacity(n as usize);
 for i in 1..=n{a.push(i as f64)}
 for x in a{s+=x} s
}
fn main(){
 let v:Vec<i32>=std::env::args().skip(1).map(|s|s.parse().unwrap()).collect();
 for _ in 0..v[2]{let t=std::time::Instant::now();let r=run(v[0],std::hint::black_box(v[1]));println!("{} {}",t.elapsed().as_secs_f64()*1000.0,r)}
}
